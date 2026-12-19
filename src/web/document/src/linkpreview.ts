// The preview of a linked note, shown while the pointer rests on a link (docs/SDD.md sections 12.23 and 12.38), as
// Obsidian's page preview does: in Read mode on a plain hover, and in Live Preview and Source while Ctrl is held,
// since there the pointer often rests on text being edited. The page asks the host, which knows what each address
// resolves to; only a link to a Markdown note, or to a heading or block of the shown note, gets an answer with a body.
// The popup shows the note as Read mode renders it, scrolled to the heading or block the link names, with the note's
// name above it, which follows the link when clicked. A link in the note is followed too, and previewed in a popup of
// its own on a plain hover, with the preview's request number, since the host resolves it from that note. The page
// sees Ctrl go down only while it has the keyboard, so the host sends Ctrl while its own controls have it.
import './linkpreview.css';

/** How long the pointer rests on a link before its preview is asked for. */
const restMilliseconds = 400;

/** How long the pointer may be off a popup and its link before the popup closes, so it can cross the gap. */
const leaveMilliseconds = 300;

/** The popup's largest size, in CSS pixels; a smaller window gets a smaller popup. */
const popupWidth = 480;
const popupHeight = 360;

/** The space kept between the link and the popup, and between the popup and the window's edge. */
const gap = 6;

/** What the popup needs from the page. */
export interface LinkPreviewHost {
  /**
   * Asks the host for a link's preview, numbered so only the newest answer shows; a link inside a preview names the
   * request that preview answered.
   */
  readonly request: (href: string, request: number, preview?: number) => void;

  /** Draws the math, code and diagrams in an element, as Read mode does. */
  readonly draw: (element: HTMLElement) => Promise<void>;

  /**
   * Follows a link, as a click on it does; a link inside a preview names the request the preview answered, since its
   * address leads from the linked note and not from the shown one.
   */
  readonly follow: (href: string, preview?: number) => void;
}

/** The host's answer: an empty body means the link has no preview. */
export interface LinkPreviewAnswer {
  readonly request: number;
  readonly title: string;
  readonly anchor: string;
  readonly body: string;
}

/** Ctrl going down or up while the window's own controls, not the page, have the keyboard. */
export interface CtrlChange {
  readonly type: 'ctrl';
  readonly down: boolean;
}

/** A box on the screen, in CSS pixels from the window's top left. */
export interface Box {
  readonly left: number;
  readonly top: number;
  readonly right: number;
  readonly bottom: number;
}

/** A link that may have a preview, and how many popups deep it is: 0 in the document, 1 in the first popup. */
interface FoundLink {
  readonly element: Element;
  readonly href: string;
  readonly depth: number;
}

/** A popup that shows, with the link it previews and the request it answered. */
interface Level {
  readonly link: FoundLink;
  readonly request: number;
  readonly popup: HTMLElement;
}

/**
 * Tells whether an address could lead to another note or to a place in one: an address with a scheme, such as
 * `https:` or `mailto:`, leaves Markpad, and a bare `#` names no place, so neither is asked about.
 * @param href The link's address, as the page holds it.
 * @returns Whether it could.
 */
export function mayPreview(href: string): boolean {
  return href.length > 0 && href !== '#' && !/^[a-z][a-z0-9+.-]*:/i.test(href);
}

/**
 * Places the popup under the link, or above it when there is more room there, and inside the window.
 * @param link The link's box.
 * @param width The window's width.
 * @param height The window's height.
 * @returns The popup's left, top, width and height.
 */
export function placePopup(
  link: Box,
  width: number,
  height: number,
): { left: number; top: number; width: number; height: number } {
  const popup = { width: Math.min(popupWidth, width - 2 * gap), height: popupHeight };
  const below = height - link.bottom - 2 * gap;
  const above = link.top - 2 * gap;
  const under = below >= popup.height || below >= above;
  const room = Math.max(under ? below : above, 0);
  const shown = Math.min(popup.height, room);
  const top = under ? link.bottom + gap : link.top - gap - shown;
  const left = Math.min(Math.max(link.left, gap), Math.max(width - gap - popup.width, gap));
  return { left, top, width: popup.width, height: shown };
}

/** Shows the preview of the link the pointer rests on, and closes it when the pointer leaves or the user acts. */
export class LinkPreviews {
  /** The popups that show, the first over the document and each later one over the one before. */
  private levels: Level[] = [];

  /** The link the pointer rests on, whose preview is waited for. */
  private pending: FoundLink | undefined;

  /** The newest request's number; an answer to an older one is dropped. */
  private requested = 0;

  /** Asks for the preview once the pointer has rested. */
  private restTimer: number | undefined;

  /** Closes the popups the pointer has stayed off, with their links. */
  private leaveTimer: number | undefined;

  /** Whether Ctrl is held, for links in the editor. */
  private ctrl = false;

  /** The last element the pointer was over, for when Ctrl is pressed without moving. */
  private under: EventTarget | null = null;

  /** The Read mode view. */
  private readonly read: HTMLElement;

  /** The editor's element. */
  private readonly editor: HTMLElement;

  /** What the popup needs from the page. */
  private readonly host: LinkPreviewHost;

  /**
   * Starts watching the pointer over the Read mode view and the editor.
   * @param read The Read mode view.
   * @param editor The editor's element.
   * @param host What the popup needs from the page.
   */
  constructor(read: HTMLElement, editor: HTMLElement, host: LinkPreviewHost) {
    this.read = read;
    this.editor = editor;
    this.host = host;
    document.addEventListener('mouseover', (event) => this.onOver(event.target, event.ctrlKey));
    document.addEventListener('mousemove', (event) => this.onMove(event));
    document.addEventListener('keydown', (event) => this.onKey(event, true), { capture: true });
    document.addEventListener('keyup', (event) => this.onKey(event, false), { capture: true });
    document.addEventListener('mousedown', (event) => this.close(event), { capture: true });
    window.addEventListener('scroll', (event) => this.close(event), { capture: true, passive: true });
    window.addEventListener('blur', () => this.close());
  }

  /**
   * Takes a message from the host: an answer to a request, or Ctrl going down or up.
   * @param message The message.
   */
  receive(message: LinkPreviewAnswer | CtrlChange): void {
    if ('down' in message) {
      this.onCtrl(message.down);
    } else {
      this.show(message);
    }
  }

  /**
   * Closes every popup and forgets the link, as when the shown tab changes. An event inside a popup, such as its own
   * scrolling or a click, closes only the popups over that one, which were placed by links that have moved.
   * @param event The event that closes them, if any.
   */
  close(event?: Event): void {
    const inside = event === undefined ? 0 : this.depthOf(event.target);
    if (inside > 0) {
      this.closeFrom(inside);
      return;
    }

    window.clearTimeout(this.restTimer);
    window.clearTimeout(this.leaveTimer);
    this.leaveTimer = undefined;
    this.pending = undefined;
    this.requested += 1;
    this.closeFrom(0);
  }

  /**
   * Shows the host's answer over the popup the link is in, or over the document, if it answers the newest request
   * and the pointer is still on the link. A link to a heading or block that the note does not hold shows nothing.
   * @param answer The answer.
   */
  private show(answer: LinkPreviewAnswer): void {
    const link = this.pending;
    if (answer.request !== this.requested || answer.body.length === 0 || link === undefined) {
      return;
    }

    this.pending = undefined;
    const parent = link.depth === 0 ? undefined : this.levels[link.depth - 1]?.request;
    const popup = this.makePopup(answer, link.href, parent);
    const body = popup.querySelector<HTMLElement>('.markpad-link-preview-body');
    const missing = link.href.startsWith('#') && body !== null && !holds(body, answer.anchor);
    if (body === null || missing || link.depth > this.levels.length) {
      return;
    }

    window.clearTimeout(this.leaveTimer);
    this.closeFrom(link.depth);
    const place = placePopup(link.element.getBoundingClientRect(), window.innerWidth, window.innerHeight);
    popup.style.left = `${place.left}px`;
    popup.style.top = `${place.top}px`;
    popup.style.width = `${place.width}px`;
    popup.style.maxHeight = `${place.height}px`;
    document.body.append(popup);
    this.levels.push({ link, request: answer.request, popup });
    void this.host.draw(body).then(() => scrollToAnchor(body, answer.anchor));
    scrollToAnchor(body, answer.anchor);
  }

  /**
   * Closes the popups from one depth on, and stops waiting for a link in one of them.
   * @param depth How many popups to keep.
   */
  private closeFrom(depth: number): void {
    for (const level of this.levels.splice(depth)) {
      level.popup.remove();
    }

    if (this.pending !== undefined && this.pending.depth > depth) {
      window.clearTimeout(this.restTimer);
      this.pending = undefined;
    }
  }

  /**
   * Follows the pointer: the popups it is off, with their links, close after a moment, and a new link starts the
   * rest timer.
   * @param target The element the pointer moved over.
   * @param ctrl Whether Ctrl is held.
   */
  private onOver(target: EventTarget | null, ctrl: boolean): void {
    this.under = target;
    this.ctrl = ctrl;
    this.leaveAfter(this.keptBy(target));
    const found = this.linkUnder(target, ctrl);
    if (found !== undefined && found.element === this.pending?.element) {
      return;
    }

    window.clearTimeout(this.restTimer);
    this.pending = undefined;
    if (found === undefined || found.element === this.levels[found.depth]?.link.element) {
      return;
    }

    this.pending = found;
    const parent = found.depth === 0 ? undefined : this.levels[found.depth - 1]?.request;
    this.restTimer = window.setTimeout(() => {
      this.requested += 1;
      this.host.request(found.href, this.requested, parent);
    }, restMilliseconds);
  }

  /**
   * Closes the popups over a depth once the pointer has stayed off them, or keeps every popup that shows.
   * @param kept How many popups the pointer keeps open.
   */
  private leaveAfter(kept: number): void {
    window.clearTimeout(this.leaveTimer);
    this.leaveTimer =
      kept < this.levels.length ? window.setTimeout(() => this.closeFrom(kept), leaveMilliseconds) : undefined;
  }

  /**
   * Counts the popups the pointer keeps open: those up to the deepest one it is over, or whose link it is over.
   * @param target The element the pointer is over.
   * @returns How many popups to keep.
   */
  private keptBy(target: EventTarget | null): number {
    if (!(target instanceof Node)) {
      return 0;
    }

    const deepest = this.levels.findLastIndex(
      (level) => level.popup.contains(target) || level.link.element.contains(target),
    );
    return deepest + 1;
  }

  /**
   * Counts the popups up to the one an element is in.
   * @param target The element.
   * @returns How many, or 0 for an element in no popup.
   */
  private depthOf(target: EventTarget | null): number {
    return target instanceof Node ? this.levels.findLastIndex((level) => level.popup.contains(target)) + 1 : 0;
  }

  /**
   * Finds the link under the pointer that may have a preview: any link in a popup or in Read mode, and in the editor
   * a styled link, which carries its address for Ctrl+click, or a link in a widget, but only while Ctrl is held.
   * @param target The element under the pointer.
   * @param ctrl Whether Ctrl is held.
   * @returns The link, or `undefined`.
   */
  private linkUnder(target: EventTarget | null, ctrl: boolean): FoundLink | undefined {
    if (!(target instanceof Element)) {
      return undefined;
    }

    const depth = this.depthOf(target);
    const inRead = depth > 0 || this.read.contains(target);
    const inEditor = this.editor.contains(target) && ctrl;
    const element = inRead ? target.closest('a[href]') : inEditor ? target.closest('a[href], [data-href]') : null;
    const href = element?.getAttribute('href') ?? element?.getAttribute('data-href') ?? '';
    return element !== null && mayPreview(href) ? { element, href, depth } : undefined;
  }

  /**
   * Notices Ctrl from the pointer's moves: the page sees Ctrl go down only while it has the keyboard, and a move with
   * Ctrl held over a link in the editor starts its preview either way.
   * @param event The move.
   */
  private onMove(event: MouseEvent): void {
    if (event.ctrlKey && !this.ctrl) {
      this.onOver(event.target, true);
    }

    this.ctrl = event.ctrlKey;
  }

  /**
   * Starts a preview when Ctrl is pressed over a link in the editor, and closes the popups on Escape or on any other
   * key, which edits or moves the cursor.
   * @param event The key event.
   * @param down Whether the key went down.
   */
  private onKey(event: KeyboardEvent, down: boolean): void {
    if (event.key === 'Control') {
      this.onCtrl(down);
    } else if (down && (this.levels.length > 0 || this.pending !== undefined)) {
      this.close();
    }
  }

  /**
   * Starts a preview when Ctrl goes down over a link in the editor, with the pointer still.
   * @param down Whether Ctrl went down.
   */
  private onCtrl(down: boolean): void {
    if (down && !this.ctrl) {
      this.onOver(this.under, true);
    }

    this.ctrl = down;
  }

  /**
   * Makes the popup: the note's name, which follows the link, over the note itself, whose own links are followed as
   * the linked note resolves them.
   * @param answer The host's answer.
   * @param href The link's address.
   * @param parent The request the popup the link is in answered, or `undefined` for a link in the document.
   * @returns The popup.
   */
  private makePopup(answer: LinkPreviewAnswer, href: string, parent: number | undefined): HTMLElement {
    const popup = document.createElement('div');
    popup.className = 'markpad-link-preview';
    popup.setAttribute('role', 'tooltip');
    popup.addEventListener('mouseleave', (event) => {
      if (event.relatedTarget === null) {
        this.leaveAfter(0);
      }
    });
    const title = document.createElement('button');
    title.type = 'button';
    title.className = 'markpad-link-preview-title';
    title.textContent = answer.title;
    title.title = 'Open ' + answer.title;
    title.addEventListener('click', () => {
      this.close();
      this.host.follow(href, parent);
    });
    const body = document.createElement('div');
    body.className = 'markpad-link-preview-body markdown-body';
    body.innerHTML = answer.body;
    body.addEventListener('click', (event) => {
      const link = (event.target as Element | null)?.closest('a[href]');
      if (link === null || link === undefined) {
        return;
      }

      event.preventDefault();
      this.close();
      this.host.follow(link.getAttribute('href') ?? '', answer.request);
    });
    popup.append(title, body);
    return popup;
  }
}

/**
 * Tells whether the popup's note holds the heading or block an anchor names.
 * @param body The popup's note.
 * @param anchor The anchor.
 * @returns Whether it does.
 */
function holds(body: HTMLElement, anchor: string): boolean {
  return anchor.length > 0 && body.querySelector(`[id="${CSS.escape(anchor)}"]`) !== null;
}

/**
 * Scrolls the popup's note to the heading or block the link names, without scrolling the document behind it.
 * @param body The popup's note.
 * @param anchor The anchor, or an empty string for the note's top.
 */
function scrollToAnchor(body: HTMLElement, anchor: string): void {
  if (anchor.length === 0) {
    return;
  }

  const target = body.querySelector(`[id="${CSS.escape(anchor)}"]`);
  if (target !== null) {
    body.scrollTop += target.getBoundingClientRect().top - body.getBoundingClientRect().top;
  }
}
