// Copy as rich text (PRD EXP-5). The document's menu copies the whole document, and copying a selection in Read mode
// copies that part, each as HTML that pastes into email or a word processor looking as Read mode draws it, in light
// colors (richstyles.ts). What only Markpad can show is made portable first: a diagram becomes a PNG image and a
// local image is embedded, math becomes MathML, a task's box becomes a character, and a link that leads only
// somewhere inside Markpad becomes its text. The page cannot write HTML to the clipboard as it is, so the host does.
import type * as Render from '@markpad/render';
import { diagramImage } from './copy';
import { caught } from './errors';
import { copyFrame, inlineStyles } from './richstyles';

/** A rich-text copy: its HTML, and its text for programs that take only text. */
export interface RichText {
  readonly html: string;
  readonly text: string;
}

/** Where an image in the copy comes from. */
export type ImageKind = 'embedded' | 'local' | 'remote' | 'missing';

/** What a page that pastes the copy cannot use, and so is left out of it. */
const leftOut = 'svg, button, input, script, style, template, iframe, video, audio, object, embed';

/** The copies under way, one after another, since they share the frame they are laid out in. */
let queue: Promise<unknown> = Promise.resolve();

/**
 * Says whether a link stays a link in the copy: one to the web or to an email address does; one to a heading, a file
 * or a note leads somewhere only Markpad can go, so it becomes its text.
 * @param href The link's address, as the rendered HTML holds it.
 * @returns Whether it stays a link.
 */
export function keepsLink(href: string): boolean {
  try {
    const address = new URL(href);
    return ['http:', 'https:', 'mailto:'].includes(address.protocol) && !address.hostname.endsWith('.markpad');
  } catch {
    return false;
  }
}

/**
 * Says where an image comes from, which decides how the copy carries it.
 * @param source The image's `src` attribute.
 * @returns `embedded` for one already in the HTML, `local` for one Markpad serves from the document's folder, which
 * the copy embeds, `remote` for one on the web, which stays a link, and `missing` for one that could not be found.
 */
export function imageKind(source: string): ImageKind {
  if (source.startsWith('data:')) {
    return 'embedded';
  }

  if (source.startsWith('https://resource.markpad/') || source.startsWith('markpad://resource/')) {
    return 'local';
  }

  return /^https?:\/\//i.test(source) ? 'remote' : 'missing';
}

/**
 * Copies a whole document, as the host rendered it.
 * @param body The rendered HTML.
 * @param renderReady The render package, which draws its math, code and diagrams.
 * @returns The copy.
 */
export async function copyDocument(body: string, renderReady: Promise<typeof Render>): Promise<RichText> {
  const render = await renderReady;
  const template = document.createElement('template');
  template.innerHTML = body;
  const diagrams = new Map<HTMLElement, string>();
  for (const block of template.content.querySelectorAll('pre.mermaid')) {
    block.replaceWith(diagramHolder(block.textContent ?? '', diagrams));
  }

  await render.draw(template.content, 'print');
  return inTurn(() => build(template.content, diagrams, render));
}

/**
 * Makes copying a selection in Read mode copy it as rich text. The text goes on the clipboard at once, and the host
 * adds the HTML beside it a moment later, once the copy is made.
 * @param view The rendered view.
 * @param renderReady The render package.
 * @param send Hands the copy to the host.
 */
export function copySelections(
  view: HTMLElement,
  renderReady: Promise<typeof Render>,
  send: (copy: RichText) => void,
): void {
  let render: typeof Render | undefined;
  void renderReady.then((loaded) => {
    render = loaded;
  });
  document.addEventListener('copy', (event) => {
    const selection = document.getSelection();
    const range = selection === null || selection.isCollapsed ? undefined : selection.getRangeAt(0);
    const loaded = render;
    if (view.hidden || range === undefined || loaded === undefined || !view.contains(range.commonAncestorContainer)) {
      return;
    }

    event.clipboardData?.setData('text/plain', selection?.toString() ?? '');
    event.preventDefault();
    const diagrams = new Map<HTMLElement, string>();
    const content = selectedContent(view, range, loaded, diagrams);
    inTurn(() => build(content, diagrams, loaded)).then(send, (error: unknown) => caught('copying a selection', error));
  });
}

/**
 * Runs a copy once the copies before it have finished.
 * @param copy Makes the copy.
 * @returns The copy.
 */
function inTurn(copy: () => Promise<RichText>): Promise<RichText> {
  const turn = queue.then(copy, copy);
  queue = turn.catch(() => undefined);
  return turn;
}

/**
 * Clones a selection with the elements around it, up to the rendered view, so a part of a list or a table is still
 * one. A diagram in it is copied whole, from its source.
 * @param view The rendered view.
 * @param range The selection.
 * @param render The render package, which knows each diagram's source.
 * @param diagrams Gets each diagram's holder in the copy, with its source.
 * @returns The selection's copy.
 */
function selectedContent(
  view: HTMLElement,
  range: Range,
  render: typeof Render,
  diagrams: Map<HTMLElement, string>,
): DocumentFragment {
  const drawn = [...view.querySelectorAll<HTMLElement>('pre.markpad-diagram')].filter((b) => range.intersectsNode(b));
  drawn.forEach((block, index) => block.setAttribute('data-markpad-copy', String(index)));
  const content = document.createDocumentFragment();
  try {
    let copied: Node = range.cloneContents();
    let node: Node | null = range.commonAncestorContainer;
    for (; node !== null && node !== view; node = node.parentNode) {
      if (node instanceof Element) {
        const shell = node.cloneNode(false) as Element;
        shell.append(copied);
        copied = shell;
      }
    }

    content.append(copied);
  } finally {
    drawn.forEach((block) => block.removeAttribute('data-markpad-copy'));
  }

  for (const block of content.querySelectorAll('pre[data-markpad-copy]')) {
    const original = drawn[Number(block.getAttribute('data-markpad-copy'))];
    block.replaceWith(diagramHolder(original === undefined ? '' : render.drawnSource(original) ?? '', diagrams));
  }

  return content;
}

/**
 * Makes the paragraph a diagram's image goes in, centered as Read mode shows it.
 * @param source The diagram's source.
 * @param diagrams Gets the holder, with the source.
 * @returns The holder.
 */
function diagramHolder(source: string, diagrams: Map<HTMLElement, string>): HTMLElement {
  const holder = document.createElement('p');
  holder.style.textAlign = 'center';
  diagrams.set(holder, source);
  return holder;
}

/**
 * Makes the copy: portable content, laid out in light colors, with each element's styles written into it.
 * @param content The content, with its math and code drawn.
 * @param diagrams Each diagram's holder, with its source.
 * @param render The render package.
 * @returns The copy.
 */
async function build(
  content: DocumentFragment,
  diagrams: Map<HTMLElement, string>,
  render: typeof Render,
): Promise<RichText> {
  makePortable(content);
  const images = [...content.querySelectorAll('img')];
  await Promise.all([
    ...[...diagrams].map(async ([holder, source]) => drawDiagram(holder, source, render)),
    ...images.map(async (image) => embedImage(image)),
  ]);

  const frameDocument = copyFrame();
  const root = frameDocument.createElement('div');
  root.className = 'markdown-body';
  root.append(frameDocument.adoptNode(content));
  frameDocument.body.replaceChildren(root);
  try {
    await Promise.allSettled([...root.querySelectorAll('img')].map(async (image) => image.decode()));
    inlineStyles(root);
    return { html: root.outerHTML, text: textOf(root) };
  } finally {
    frameDocument.body.replaceChildren();
  }
}

/**
 * Turns what only Markpad can show into what a pasting program can: math into MathML, a task's box into a
 * character, a link inside Markpad into its text; and leaves out icons, buttons and players.
 * @param content The content.
 */
function makePortable(content: DocumentFragment): void {
  for (const block of content.querySelectorAll('pre.markpad-math-block')) {
    const holder = document.createElement('div');
    holder.append(...block.childNodes);
    block.replaceWith(holder);
  }

  for (const display of content.querySelectorAll('.katex-display')) {
    const holder = document.createElement('div');
    holder.style.textAlign = 'center';
    holder.append(display.querySelector('math') ?? '');
    display.replaceWith(holder);
  }

  for (const math of content.querySelectorAll('.katex')) {
    math.replaceWith(math.querySelector('math') ?? '');
  }

  for (const annotation of content.querySelectorAll('annotation')) {
    annotation.closest('math')?.setAttribute('alttext', annotation.textContent ?? '');
    annotation.remove();
  }

  for (const box of content.querySelectorAll('input[type="checkbox"]')) {
    box.replaceWith(box.hasAttribute('checked') ? '☑' : '☐');
  }

  for (const link of content.querySelectorAll('a')) {
    if (!keepsLink(link.getAttribute('href') ?? '')) {
      link.replaceWith(...link.childNodes);
    }
  }

  content.querySelectorAll(leftOut).forEach((element) => element.remove());
}

/**
 * Reads the copy's text as it is laid out, with each formula as its TeX, which reads better as text than MathML's
 * symbols do one to a line.
 * @param root The copy, laid out.
 * @returns The text.
 */
function textOf(root: HTMLElement): string {
  const formulas = [...root.querySelectorAll('math')].map((math) => {
    const tex = root.ownerDocument.createTextNode(math.getAttribute('alttext') ?? math.textContent);
    math.replaceWith(tex);
    return [math, tex] as const;
  });
  const text = root.innerText;
  formulas.forEach(([math, tex]) => tex.replaceWith(math));
  return text;
}

/**
 * Puts a diagram's image, drawn in light colors, in its holder; a diagram Mermaid cannot draw is copied as its source.
 * @param holder The holder.
 * @param source The diagram's source.
 * @param render The render package.
 */
async function drawDiagram(holder: HTMLElement, source: string, render: typeof Render): Promise<void> {
  try {
    const drawn = await diagramImage(await render.lightDrawing(source));
    const image = document.createElement('img');
    image.alt = 'Diagram';
    image.width = Math.round(drawn.width);
    image.height = Math.round(drawn.height);
    image.src = await dataAddress(drawn.png);
    holder.append(image);
  } catch (error) {
    caught('copying a diagram', error);
    const block = document.createElement('pre');
    block.append(document.createElement('code'));
    block.firstElementChild?.append(source);
    holder.replaceWith(block);
  }
}

/**
 * Embeds a local image in the copy, which would find nothing at Markpad's address once pasted. An image that could
 * not be found or read is copied as its description.
 * @param image The image.
 */
async function embedImage(image: HTMLImageElement): Promise<void> {
  const source = image.getAttribute('src') ?? '';
  const kind = imageKind(source);
  image.loading = 'eager';
  if (kind === 'local') {
    try {
      const response = await fetch(source);
      if (response.ok) {
        image.src = await dataAddress(await response.blob());
        return;
      }
    } catch (error) {
      caught('copying an image', error);
    }
  }

  if (kind === 'local' || kind === 'missing') {
    image.replaceWith(image.alt);
  }
}

/**
 * Reads a file's bytes as a `data:` address.
 * @param blob The bytes.
 * @returns The address.
 */
function dataAddress(blob: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(reader.result as string);
    reader.onerror = () => reject(reader.error ?? new Error('The image could not be read.'));
    reader.readAsDataURL(blob);
  });
}
