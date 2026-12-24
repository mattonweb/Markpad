// The document page. In Read mode the host sends rendered HTML; the page patches it in, draws its math, code and
// diagrams, and reports link clicks and what is in view. In Live Preview, Source and plain-text modes the editor shows
// the tab's text and sends its edits (editor.ts); in Live Preview it also draws the host's maps (preview.ts). The page
// decides nothing about the document: every link that leaves the page goes to the host, which knows what each address
// resolves to (PRD NAV-3).
import type { Completion } from '@codemirror/autocomplete';
import morphdom from 'morphdom';
import type * as Render from '@markpad/render';
import { blockAt, visibleRange, type BlockBox } from './blocks';
import type {
  CommandMessage,
  HostMessage,
  PageMessage,
  PreferencesMessage,
  RenderedMessage,
  SelectMessage,
  TabId,
} from './bridge';
import { showCopyButtons } from './copy';
import { EditorTabs } from './editor';
import { formatCommands, type FormatCommand, type TableSize } from './formatting';
import { EmojiShortcodes } from './emoji';
import { TabHeadings } from './headings';
import { languageOptions } from './languages';
import { LinkPreviews } from './linkpreview';
import { preparePlainPrint, preparePrint } from './print';
import { type DiagramFormat, showDiagram } from './diagramFiles';
import { caught, reportErrors } from './errors';
import { copyDocument, copySelections } from './richtext';
import { sendShortcuts } from './shortcuts';
import { HostRequests, type SpellingAnswer } from './spelling';
import { Viewer } from './viewer';
import './document.css';

declare global {
  interface Window {
    /** Injected by Avalonia's WebView: sends a string to the host's WebMessageReceived event. */
    invokeCSharpAction?: (body: string) => void;

    /** WebView2's own bridge, on Windows: a message sent with files gives the host their paths. */
    chrome?: { webview?: { postMessageWithAdditionalObjects?: (message: string, objects: readonly File[]) => void } };

    /** Called by the host, through InvokeScript, with each message for the page. */
    markpad: { receive(message: HostMessage): void };
  }
}

/** How long the view must stay still before the page reports what is in view. */
const settleMilliseconds = 120;

const view = document.getElementById('read') as HTMLElement;

const editorElement = document.getElementById('editor') as HTMLElement;

const printCopy = document.getElementById('print') as HTMLElement;

/** Where the host serves the render package from, out of Markpad.Adapter.Markdown. Loaded at run time, not bundled. */
const renderAddress = '/render/render.js';

/** The render package, typed from its source in the workspace. */
const renderReady = import(/* @vite-ignore */ renderAddress) as Promise<typeof Render>;

/** The code languages as completions, made the first time a fence asks for them, which loads highlight.js. */
let languages: Promise<readonly Completion[]> | undefined;

let shownTab: TabId | undefined;
let readMode = true;
let settleTimer: number | undefined;

/**
 * Sends a message to the host.
 * @param message The message.
 */
function send(message: PageMessage): void {
  window.invokeCSharpAction?.(JSON.stringify(message));
}

// From here on, an error the page's scripts throw goes to the host's log, whether or not the page catches it.
reportErrors(window, send);

/**
 * Sends dropped files to the host through WebView2, which gives the host each file's path (PRD IMG-11).
 * @param tabId The tab the files were dropped on.
 * @param files The files.
 * @returns Whether they were sent: false without WebView2.
 */
function sendFiles(tabId: TabId, files: readonly File[]): boolean {
  const webview = window.chrome?.webview;
  if (webview?.postMessageWithAdditionalObjects === undefined) {
    return false;
  }

  webview.postMessageWithAdditionalObjects(JSON.stringify({ type: 'filesDropped', tabId }), files);
  return true;
}

const viewer = new Viewer();
const headings = new TabHeadings();
const emoji = new EmojiShortcodes();
/** The page's requests for spelling advice on a right-clicked word, which the host answers at once. */
const advice = new HostRequests<string, SpellingAnswer>(
  (request, word) => send({ type: 'checkWord', request, word }),
  1000,
);

/** The page's requests to check the words in view, which the host may take longer over for many words. */
const checks = new HostRequests<readonly string[], readonly string[]>(
  (request, words) => send({ type: 'checkWords', request, words }),
  10_000,
);

const editors = new EditorTabs(editorElement, {
  sendChanges: (tabId, baseVersion, version, changes) =>
    send({ type: 'changes', tabId, baseVersion, version, changes }),
  sendViewState: (tabId, cursor, scrollTop) => send({ type: 'viewState', tabId, cursor, scrollTop }),
  sendVisibleRange: (tabId, from, to) => send({ type: 'visibleRange', tabId, from, to }),
  sendMapNow: (tabId) => send({ type: 'mapNow', tabId }),
  sendImage: (tabId, image) => send({ type: 'imageInserted', tabId, ...image }),
  sendFiles: (tabId, files) => sendFiles(tabId, files),
  sendPickImage: (tabId) => send({ type: 'pickImage', tabId }),
  sendBlock: (tabId, heading, formats) => send({ type: 'block', tabId, heading, formats }),
  sendStatus: (tabId, status) => send({ type: 'selection', tabId, ...status }),
  sendPaste: (tabId, html, text) => send({ type: 'paste', tabId, html, text }),
  checkWords: (words) => checks.ask(words),
  adviseSpelling: (word) => advice.ask(word),
  addWord: (word) => send({ type: 'addWord', word }),
  headingsOf: (tabId) => headings.of(tabId),
  emojiOptions: () => emoji.all(),
  languageOptions: () =>
    (languages ??= renderReady.then(async (render) => languageOptions(await render.codeLanguages()))),
  draw: (element) => void renderReady.then((render) => render.draw(element)),
  followLink,
  openPicture,
});

const previews = new LinkPreviews(view, editorElement, {
  request: (href, request, preview) =>
    shownTab !== undefined &&
    send({ type: 'previewLink', tabId: shownTab, href, request, ...(preview === undefined ? {} : { preview }) }),
  draw: async (element) => (await renderReady).draw(element),
  follow: followLink,
});

/**
 * Gets the table size a command message carries, which the toolbar's size picker chose.
 * @param message The message.
 * @returns The size, or `undefined` for the table of the toolbar's button and for every other command.
 */
function tableSizeOf(message: CommandMessage): TableSize | undefined {
  return message.columns === undefined || message.rows === undefined
    ? undefined
    : { columns: message.columns, rows: message.rows };
}

/**
 * Handles a message from the host.
 * @param message The message.
 */
function receive(message: HostMessage): void {
  switch (message.type) {
    case 'preferences':
      prefer(message);
      break;
    case 'zoom':
      document.documentElement.style.setProperty('--markpad-zoom', String(message.percent / 100));
      break;
    case 'spelling':
      advice.answer(message.request, message);
      break;
    case 'misspelledWords':
      checks.answer(message.request, message.words);
      break;
    case 'linkPreview':
    case 'ctrl':
      previews.receive(message);
      break;
    case 'rendered':
      void show(message);
      break;
    case 'reveal':
      reveal(message.position);
      break;
    case 'load':
      editors.load(message);
      break;
    case 'select':
      select(message);
      break;
    case 'close':
      editors.close(message.tabId);
      headings.forget(message.tabId);
      break;
    case 'flush':
      send({ type: 'flushed', tabId: message.tabId, ...editors.flush(message.tabId, message.history === true) });
      break;
    case 'livePreviewMap':
      editors.showMap(message);
      break;
    case 'problems':
      editors.showProblems(message);
      break;
    case 'problemList':
      editors.toggleProblems(message.tabId);
      break;
    case 'headings':
      headings.remember(message);
      break;
    case 'emoji':
      emoji.remember(message);
      break;
    case 'command':
      if ((formatCommands as readonly string[]).includes(message.command)) {
        editors.format(message.tabId, message.command as FormatCommand, tableSizeOf(message));
      }

      break;
    case 'insertText':
      editors.insert(message.tabId, message.text, message.blocks, message.below);
      break;
    case 'print':
      void print(message.title, async () => preparePrint(printCopy, message.body, message.title, await renderReady));
      break;
    case 'printText':
      void print(message.title, () => {
        preparePlainPrint(printCopy, message.text, message.title);
        return Promise.resolve();
      });
      break;
    case 'copyRichText':
      copyDocument(message.body, renderReady).then(
        (copy) => send({ type: 'richText', ...copy, document: true }),
        (error: unknown) => {
          caught('copying a document', error);
          send({ type: 'richText', html: '', text: '', document: true });
        },
      );
      break;
  }
}

/**
 * Lays out the print copy, then tells the host it can print. The host waits for the answer, so it is sent even when
 * drawing fails.
 * @param title The document's title, which the PDF and the print dialog take.
 * @param prepare Lays the document out in the print copy.
 */
async function print(title: string, prepare: () => Promise<void>): Promise<void> {
  try {
    document.title = title;
    await prepare();
  } finally {
    send({ type: 'printReady' });
  }
}

/**
 * Applies the user's editor settings: line numbers and wrapping in the editor, the font through the style sheet's
 * properties, which only Source and plain text use.
 * @param message The settings.
 */
function prefer(message: PreferencesMessage): void {
  const style = document.documentElement.style;
  if (message.fontFamily === '') {
    style.removeProperty('--editor-font-family');
  } else {
    style.setProperty('--editor-font-family', message.fontFamily);
  }

  style.setProperty('--editor-font-size', `${message.fontSize}px`);
  editors.prefer({ lineNumbers: message.lineNumbers, wordWrap: message.wordWrap, spellCheck: message.spellCheck });
}

/**
 * Shows a tab in a mode: the editor for Live Preview, Source and plain text, the rendered view for Read, which the
 * host fills with a `rendered` message.
 * @param message The tab and mode.
 */
function select(message: SelectMessage): void {
  viewer.close();
  previews.close();
  readMode = message.mode === 'read';
  view.hidden = !readMode;
  editorElement.hidden = readMode;
  if (message.mode === 'read') {
    editors.hide();
    if (shownTab !== message.tabId) {
      view.replaceChildren();
      window.scrollTo(0, 0);
    }

    shownTab = message.tabId;
    editors.reportStatus(message.tabId);
    return;
  }

  shownTab = message.tabId;
  editors.select(message.tabId, message.mode);
}

/**
 * Shows a tab's rendered HTML. morphdom changes only what differs, so the scroll position holds and drawings whose
 * source did not change are kept.
 * @param message The rendered HTML.
 */
async function show(message: RenderedMessage): Promise<void> {
  const render = await renderReady;
  if (shownTab !== message.tabId || !readMode) {
    return;
  }

  morphdom(view, '<main>' + message.body + '</main>', {
    childrenOnly: true,
    onBeforeElUpdated: (from, to) => keepDrawing(render, from, to),
  });
  await render.draw(view);
  reportVisibleRange();
}

/**
 * Decides whether morphdom updates an element. A drawn element whose source has not changed keeps its drawing; one
 * whose source changed is forgotten so the next draw starts again.
 * @param render The render package.
 * @param from The element on the page.
 * @param to The element in the new HTML.
 * @returns Whether morphdom should update the element.
 */
function keepDrawing(render: typeof Render, from: HTMLElement, to: HTMLElement): boolean {
  const source = render.drawnSource(from);
  if (source === undefined) {
    return true;
  }

  if (source !== to.textContent) {
    render.forgetDrawn(from);
    return true;
  }

  const offset = to.getAttribute('data-source-from');
  if (offset !== null) {
    from.setAttribute('data-source-from', offset);
  }

  return false;
}

/**
 * Scrolls to the block holding a source offset.
 * @param position The source offset.
 */
function reveal(position: number): void {
  if (!readMode) {
    editors.reveal(position);
    return;
  }

  const blocks = [...view.querySelectorAll<HTMLElement>('[data-source-from]')];
  const index = blockAt(blocks.map(sourceOffset), position);
  blocks[index]?.scrollIntoView({ block: 'start' });
}

/**
 * Scrolls to an anchor in this document, such as a heading or a footnote.
 * @param href The link's address, starting with `#`.
 */
function scrollToAnchor(href: string): void {
  const id = decodeURIComponent(href.slice(1));
  document.getElementById(id)?.scrollIntoView({ block: 'start' });
}

/**
 * Handles a click on a link: anchors scroll here; every other address goes to the host.
 * @param event The click.
 */
function onLinkClick(event: MouseEvent): void {
  const link = (event.target as Element | null)?.closest('a[href]');
  if (link === null || link === undefined || shownTab === undefined) {
    return;
  }

  event.preventDefault();
  const href = link.getAttribute('href') ?? '';
  if (href.startsWith('#')) {
    scrollToAnchor(href);
    return;
  }

  send({ type: 'linkActivated', tabId: shownTab, href });
}

/**
 * Opens an image or a diagram clicked in Read mode in the viewer (PRD IMG-10, NAV-5). An image inside a link follows
 * the link instead, and a click that ends a selection of a diagram's text keeps the selection.
 * @param event The click.
 */
function onPictureClick(event: MouseEvent): void {
  const target = event.target as Element | null;
  const picture = target?.closest<HTMLElement>('img, .markpad-diagram');
  const selecting = window.getSelection()?.isCollapsed === false;
  if (picture !== null && picture !== undefined && picture.closest('a[href]') === null && !selecting) {
    openPicture(picture);
  }
}

/**
 * Opens an image or a drawn diagram in the viewer.
 * @param picture The `img` element, or the diagram's `pre` element.
 */
function openPicture(picture: HTMLElement): void {
  if (picture instanceof HTMLImageElement) {
    void viewer.showImage(picture);
  } else {
    showDiagram(viewer, picture, renderReady, saveDiagram);
  }
}

/**
 * Sends a diagram's file to the host, which asks where to save it.
 * @param format The file type.
 * @param data The file's bytes as base64, empty when it could not be made.
 */
function saveDiagram(format: DiagramFormat, data: string): void {
  if (shownTab !== undefined) {
    send({ type: 'saveDiagram', tabId: shownTab, format, data });
  }
}

/**
 * Sends a link Ctrl+clicked in Live Preview, or clicked in a preview, to the host, which knows what it resolves to.
 * @param href The link's address.
 * @param preview For a link in a preview, the request the preview answered.
 */
function followLink(href: string, preview?: number): void {
  if (shownTab !== undefined && href.length > 0) {
    send({ type: 'linkActivated', tabId: shownTab, href, ...(preview === undefined ? {} : { preview }) });
  }
}

/** Reports what is in view once scrolling settles. */
function onScroll(): void {
  window.clearTimeout(settleTimer);
  settleTimer = window.setTimeout(reportVisibleRange, settleMilliseconds);
}

/** Sends the source offsets of the blocks in view, which the host uses to highlight the outline (PRD NAV-1). */
function reportVisibleRange(): void {
  if (shownTab === undefined || !readMode) {
    return;
  }

  const boxes = [...view.querySelectorAll<HTMLElement>('[data-source-from]')].map(boxOf);
  const range = visibleRange(boxes, window.innerHeight);
  if (range !== undefined) {
    send({ type: 'visibleRange', tabId: shownTab, from: range.from, to: range.to });
  }
}

/**
 * Reads a block's source offset and where it sits in the viewport.
 * @param block The block.
 * @returns Its offset and position.
 */
function boxOf(block: HTMLElement): BlockBox {
  const rectangle = block.getBoundingClientRect();
  return { from: sourceOffset(block), top: rectangle.top, bottom: rectangle.bottom };
}

/**
 * Reads a block's source offset.
 * @param block The block.
 * @returns The offset in its `data-source-from` attribute.
 */
function sourceOffset(block: HTMLElement): number {
  return Number(block.getAttribute('data-source-from'));
}

/** Draws diagrams again when Windows switches between light and dark (PRD UI-1). */
async function onThemeChanged(): Promise<void> {
  const render = await renderReady;
  await render.redraw(view);
}

window.markpad = { receive };
view.addEventListener('click', onLinkClick);
view.addEventListener('click', onPictureClick);
view.addEventListener('auxclick', onLinkClick);
showCopyButtons(view, renderReady);
copySelections(view, renderReady, (copy) => send({ type: 'richText', ...copy, document: false }));
sendShortcuts(send);
window.addEventListener('scroll', onScroll, { passive: true });
window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => void onThemeChanged());
void renderReady.then((render) => {
  render.onDiagramFailure((error) => caught('drawing a diagram', error));
  send({ type: 'ready' });
});
