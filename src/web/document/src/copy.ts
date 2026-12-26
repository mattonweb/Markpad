// Copy buttons in Read mode (PRD NAV-8). One button shows at the top right of the code block or diagram under the mouse: a code
// block copies its text, and a diagram copies as a PNG image. The image is drawn again in light colors on white, as
// printing draws it, since it is pasted into documents and email. The button sits outside the rendered view, so
// patching new HTML in never removes it, and selecting the document's text never takes it in.
import type * as Render from '@markpad/render';
import { caught } from './errors';

/** What a block's button copies: a code block's text, or a diagram as an image. */
export type CopyKind = 'code' | 'diagram';

/** The size of a diagram's image, in pixels. */
export interface ImageSize {
  readonly width: number;
  readonly height: number;
}

/** A diagram's image, and the size it is shown at, in CSS pixels. */
export interface DiagramImage {
  readonly png: Blob;
  readonly width: number;
  readonly height: number;
}

/** How long the button says how the copy went, in milliseconds. */
export const confirmMilliseconds = 1500;

/** Image pixels for each of the diagram's own units, so the image stays sharp on a high-resolution screen. */
const imageScale = 2;

/** The longest side of a diagram's image, in pixels, well inside what a canvas can hold. */
const maxImageSide = 8192;

/** The button's text and its accessible name, for each kind of block. */
const labels: Readonly<Record<CopyKind, { readonly text: string; readonly name: string }>> = {
  code: { text: 'Copy', name: 'Copy code' },
  diagram: { text: 'Copy image', name: 'Copy diagram as image' },
};

/**
 * Decides what a `pre` block's button copies, from its class names and its `code` element's. A diagram is copied
 * only once Mermaid has drawn it; math, which KaTeX draws from a `math` code block, gets no button.
 * @param blockClasses The `pre` element's class attribute.
 * @param codeClasses The class attribute of the `code` element directly inside it, or undefined when it has none.
 * @returns What the button copies, or undefined for a block with no button.
 */
export function copyKindOf(blockClasses: string, codeClasses: string | undefined): CopyKind | undefined {
  const block = blockClasses.split(/\s+/);
  if (block.includes('markpad-diagram')) {
    return 'diagram';
  }

  const math = block.includes('markpad-math-block') || /(?:^|\s)language-math(?:\s|$)/.test(codeClasses ?? '');
  return codeClasses === undefined || math || block.includes('mermaid') ? undefined : 'code';
}

/**
 * Gives the text a code block copies: its text without the line break Markdig ends every code block with.
 * @param text The `code` element's text.
 * @returns The text to copy.
 */
export function codeToCopy(text: string): string {
  return text.endsWith('\n') ? text.slice(0, -1) : text;
}

/**
 * Gives the size of a diagram's image from its SVG's view box: twice the diagram's own size, or less when that would
 * make a side longer than the limit.
 * @param viewBox The SVG's `viewBox` attribute: its left, top, width and height.
 * @returns The size, or undefined when the view box has no area.
 */
export function imageSize(viewBox: string): ImageSize | undefined {
  const [, , width = Number.NaN, height = Number.NaN] = viewBox.trim().split(/[\s,]+/).map(Number);
  if (!(width > 0 && height > 0)) {
    return undefined;
  }

  const scale = Math.min(imageScale, maxImageSide / Math.max(width, height));
  return { width: Math.ceil(width * scale), height: Math.ceil(height * scale) };
}

/**
 * Makes a PNG of a diagram's drawing at twice the diagram's own size: on white for copying (PRD NAV-8, EXP-5), or
 * on nothing for saving (PRD NAV-5).
 * @param markup The diagram's SVG markup.
 * @param transparent Whether the image's background is transparent rather than white.
 * @returns The PNG, with the diagram's own size, which it is shown at.
 */
export async function diagramImage(markup: string, transparent = false): Promise<DiagramImage> {
  const template = document.createElement('template');
  template.innerHTML = markup;
  const svg = template.content.querySelector('svg');
  const viewBox = svg?.getAttribute('viewBox') ?? '';
  const size = imageSize(viewBox);
  if (svg === null || size === undefined) {
    throw new Error('The diagram has no size to copy.');
  }

  svg.setAttribute('width', String(size.width));
  svg.setAttribute('height', String(size.height));
  svg.style.removeProperty('max-width');
  if (transparent) {
    svg.style.removeProperty('background-color');
  }

  const image = new Image();
  image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(new XMLSerializer().serializeToString(svg));
  await image.decode();
  const canvas = new OffscreenCanvas(size.width, size.height);
  const context = canvas.getContext('2d');
  if (context === null) {
    throw new Error('The page could not draw the diagram.');
  }

  if (!transparent) {
    context.fillStyle = '#ffffff';
    context.fillRect(0, 0, size.width, size.height);
  }

  context.drawImage(image, 0, 0, size.width, size.height);
  const [, , width = 0, height = 0] = viewBox.trim().split(/[\s,]+/).map(Number);
  return { png: await canvas.convertToBlob({ type: 'image/png' }), width, height };
}

/**
 * Shows the copy button over the code blocks and diagrams of the rendered view.
 * @param view The rendered view.
 * @param renderReady The render package, which draws the diagram's image.
 */
export function showCopyButtons(view: HTMLElement, renderReady: Promise<typeof Render>): void {
  const button = new CopyButton(view, renderReady);
  document.addEventListener('mouseover', (event) => button.follow(event.target));
  document.documentElement.addEventListener('mouseleave', () => button.hide());
  window.addEventListener('resize', () => button.refresh());
  // A new render, a switch to editing or another tab can take the block away with the mouse still.
  new MutationObserver(() => button.refresh())
    .observe(view, { attributes: true, attributeFilter: ['hidden'], childList: true, subtree: true });
}

/** The one copy button, and the block it is over. */
class CopyButton {
  private readonly element = document.createElement('button');
  private readonly view: HTMLElement;
  private readonly renderReady: Promise<typeof Render>;
  private block: HTMLElement | undefined;
  private kind: CopyKind = 'code';
  private confirmTimer: number | undefined;

  /**
   * Creates the button, hidden, outside the rendered view.
   * @param view The rendered view.
   * @param renderReady The render package.
   */
  constructor(view: HTMLElement, renderReady: Promise<typeof Render>) {
    this.view = view;
    this.renderReady = renderReady;
    this.element.type = 'button';
    this.element.className = 'markpad-copy';
    this.element.hidden = true;
    this.element.addEventListener('click', () => void this.copy());
    document.body.append(this.element);
  }

  /**
   * Moves the button to the block under the mouse, or hides it when that is not a block with a button.
   * @param target The element the mouse is over.
   */
  follow(target: EventTarget | null): void {
    if (!(target instanceof Element) || this.element.contains(target)) {
      return;
    }

    const block = target.closest('pre');
    const kind = block === null || !this.view.contains(block) ? undefined : kindOf(block);
    if (block === null || kind === undefined) {
      this.hide();
    } else if (block !== this.block) {
      this.showOver(block, kind);
    }
  }

  /** Hides the button. */
  hide(): void {
    this.block = undefined;
    this.element.hidden = true;
  }

  /** Keeps the button at its block's corner after the page changes, and hides it once the block is gone. */
  refresh(): void {
    if (this.block === undefined) {
      return;
    }

    if (this.view.hidden || !this.block.isConnected) {
      this.hide();
    } else {
      this.place(this.block);
    }
  }

  /**
   * Shows the button over a block.
   * @param block The block.
   * @param kind What its button copies.
   */
  private showOver(block: HTMLElement, kind: CopyKind): void {
    this.block = block;
    this.kind = kind;
    this.label(labels[kind].text);
    this.element.setAttribute('aria-label', labels[kind].name);
    this.element.title = labels[kind].name;
    this.place(block);
    this.element.hidden = false;
  }

  /**
   * Puts the button at a block's top right corner, in the document, so it scrolls with the block.
   * @param block The block.
   */
  private place(block: HTMLElement): void {
    const box = block.getBoundingClientRect();
    this.element.style.top = `${box.top + window.scrollY + 8}px`;
    this.element.style.right = `${document.documentElement.clientWidth - box.right - window.scrollX + 8}px`;
  }

  /** Copies the block, then says for a moment how it went. */
  private async copy(): Promise<void> {
    const block = this.block;
    if (block === undefined || !block.isConnected) {
      this.hide();
      return;
    }

    try {
      // The clipboard takes the image's promise at once, while the click still lets the page write to it.
      await (this.kind === 'diagram'
        ? navigator.clipboard.write([new ClipboardItem({ 'image/png': this.copyImage(block) })])
        : navigator.clipboard.writeText(codeToCopy(block.querySelector(':scope > code')?.textContent ?? '')));
      this.confirm('Copied');
    } catch (error) {
      caught(this.kind === 'diagram' ? 'copying a diagram' : 'copying code', error);
      this.confirm('Could not copy');
    }
  }

  /**
   * Draws a diagram again in light colors and makes a PNG of it on white.
   * @param block The diagram's `pre` element.
   * @returns The PNG.
   */
  private async copyImage(block: HTMLElement): Promise<Blob> {
    const render = await this.renderReady;
    const image = await diagramImage(await render.lightDrawing(render.drawnSource(block) ?? ''));
    return image.png;
  }

  /**
   * Shows how the copy went, then the button's own text again.
   * @param text What to say.
   */
  private confirm(text: string): void {
    this.label(text);
    window.clearTimeout(this.confirmTimer);
    this.confirmTimer = window.setTimeout(() => this.label(labels[this.kind].text), confirmMilliseconds);
  }

  /**
   * Sets the button's text.
   * @param text The text.
   */
  private label(text: string): void {
    this.element.textContent = text;
  }
}

/**
 * Decides what a block's button copies.
 * @param block The `pre` element.
 * @returns What the button copies, or undefined for a block with no button.
 */
function kindOf(block: HTMLElement): CopyKind | undefined {
  return copyKindOf(block.className, block.querySelector(':scope > code')?.className);
}
