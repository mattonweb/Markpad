// The preview of a linked note, shown while the pointer rests on a link (docs/SDD.md section 12.23), as Obsidian's
// page preview does: in Read mode on a plain hover, and in Live Preview and Source while Ctrl is held, since there the
// pointer often rests on text being edited. The page asks the host, which knows what each address resolves to; only a
// link to a Markdown note gets an answer with a body. The popup shows the note as Read mode renders it, scrolled to
// the heading or block the link names, with the note's name above it, which follows the link when clicked. A link in
// the note is followed too, with the preview's request number, since the host resolves it from the linked note.
// The page sees Ctrl go down only while it has the keyboard, so the host sends Ctrl while its own controls have it.
import './linkpreview.css';

/** How long the pointer rests on a link before its preview is asked for. */
const restMilliseconds = 400;

/** How long the pointer may be off both the link and the popup before the popup closes, so it can cross the gap. */
const leaveMilliseconds = 300;

/** The popup's largest size, in CSS pixels; a smaller window gets a smaller popup. */
const popupWidth = 480;
const popupHeight = 360;

/** The space kept between the link and the popup, and between the popup and the window's edge. */
const gap = 6;

/** What the popup needs from the page. */
export interface LinkPreviewHost {
  /** Asks the host for a link's preview, numbered so only the newest answer shows. */
  readonly request: (href: string, request: number) => void;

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

/**
 * Tells whether an address could lead to another note: anchors stay in the document, and an address with a scheme,
 * such as `https:` or `mailto:`, leaves Markpad, so neither is asked about.
 * @param href The link's address, as the page holds it.
 * @returns Whether it could.
 */
export function mayPreview(href: string): boolean {
  return href.length > 0 && !href.startsWith('#') && !/^[a-z][a-z0-9+.-]*:/i.test(href);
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

/**
 * Finds the link under the pointer that may have a preview: any link in Read mode, and in the editor a styled link,
 * which carries its address for Ctrl+click, or a link in a widget, but only while Ctrl is held.
 * @param target The element under the pointer.
 * @param read The Read mode view.
 * @param editor The editor's element.
 * @param ctrl Whether Ctrl is held.
 * @returns The link's element and address, or `undefined`.
 */
function linkUnder(
  target: EventTarget | null,
  read: HTMLElement,
  editor: HTMLElement,
  ctrl: boolean,
): { element: Element; href: string } | undefined {
  if (!(target instanceof Element)) {
    return undefined;
  }

  const inRead = read.contains(target);
  const inEditor = editor.contains(target) && ctrl;
  const element = inRead ? target.closest('a[href]') : inEditor ? target.closest('a[href], [data-href]') : null;
  const href = element?.getAttribute('href') ?? element?.getAttribute('data-href') ?? '';
  return element !== null && mayPreview(href) ? { element, href } : undefined;
}

/** Shows the preview of the link the pointer rests on, and closes it when the pointer leaves or the user acts. */
export class LinkPreviews {
  /** The link the pointer rests on, or the one the popup shows. */
  private link: { element: Element; href: string } | undefined;

  /** The newest request's number; an answer to an older one is dropped. */
  private requested = 0;

  /** The popup, while one shows. */
  private popup: HTMLElement | undefined;

  /** Asks for the preview once the pointer has rested. */
  private restTimer: number | undefined;

  /** Closes the popup once the pointer has stayed off it and the link. */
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
    document.addEventListener('mousedown', (event) => this.onDown(event), { capture: true });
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
   * Shows the host's answer, if it answers the newest request and the pointer is still on the link.
   * @param answer The answer.
   */
  private show(answer: LinkPreviewAnswer): void {
    if (answer.request !== this.requested || answer.body.length === 0 || this.link === undefined) {
      return;
    }

    this.popup?.remove();
    const popup = this.makePopup(answer, this.link.href);
    const place = placePopup(this.link.element.getBoundingClientRect(), window.innerWidth, window.innerHeight);
    popup.style.left = `${place.left}px`;
    popup.style.top = `${place.top}px`;
    popup.style.width = `${place.width}px`;
    popup.style.maxHeight = `${place.height}px`;
    document.body.append(popup);
    this.popup = popup;
    const body = popup.querySelector<HTMLElement>('.markpad-link-preview-body');
    if (body !== null) {
      void this.host.draw(body).then(() => scrollToAnchor(body, answer.anchor));
      scrollToAnchor(body, answer.anchor);
    }
  }

  /**
   * Closes the popup and forgets the link, as when the shown tab changes; an event inside the popup, such as its own
   * scrolling, leaves it open.
   * @param event The event that closes it, if any.
   */
  close(event?: Event): void {
    if (event !== undefined && this.popup?.contains(event.target as Node) === true) {
      return;
    }

    window.clearTimeout(this.restTimer);
    window.clearTimeout(this.leaveTimer);
    this.restTimer = undefined;
    this.leaveTimer = undefined;
    this.requested += 1;
    this.link = undefined;
    this.popup?.remove();
    this.popup = undefined;
  }

  /**
   * Follows the pointer: a new link starts the rest timer, and leaving both the link and the popup starts the leave
   * timer.
   * @param target The element the pointer moved over.
   * @param ctrl Whether Ctrl is held.
   */
  private onOver(target: EventTarget | null, ctrl: boolean): void {
    this.under = target;
    this.ctrl = ctrl;
    if (this.popup !== undefined && target instanceof Node && this.popup.contains(target)) {
      window.clearTimeout(this.leaveTimer);
      return;
    }

    const found = linkUnder(target, this.read, this.editor, ctrl);
    if (found !== undefined && found.element === this.link?.element) {
      window.clearTimeout(this.leaveTimer);
      return;
    }

    if (found === undefined) {
      window.clearTimeout(this.restTimer);
      if (this.popup === undefined) {
        this.link = undefined;
      } else {
        window.clearTimeout(this.leaveTimer);
        this.leaveTimer = window.setTimeout(() => this.close(), leaveMilliseconds);
      }

      return;
    }

    this.close();
    this.link = found;
    this.restTimer = window.setTimeout(() => {
      this.requested += 1;
      this.host.request(found.href, this.requested);
    }, restMilliseconds);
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
   * Starts a preview when Ctrl is pressed over a link in the editor, and closes the popup on Escape or on any other
   * key, which edits or moves the cursor.
   * @param event The key event.
   * @param down Whether the key went down.
   */
  private onKey(event: KeyboardEvent, down: boolean): void {
    if (event.key === 'Control') {
      this.onCtrl(down);
    } else if (down && this.popup !== undefined) {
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
   * Closes the popup on a click anywhere but in it.
   * @param event The press.
   */
  private onDown(event: MouseEvent): void {
    this.close(event);
  }

  /**
   * Makes the popup: the note's name, which follows the link, over the note itself, whose own links are followed as
   * the linked note resolves them.
   * @param answer The host's answer.
   * @param href The link's address.
   * @returns The popup.
   */
  private makePopup(answer: LinkPreviewAnswer, href: string): HTMLElement {
    const popup = document.createElement('div');
    popup.className = 'markpad-link-preview';
    popup.setAttribute('role', 'tooltip');
    popup.addEventListener('mouseleave', () => {
      this.leaveTimer = window.setTimeout(() => this.close(), leaveMilliseconds);
    });
    const title = document.createElement('button');
    title.type = 'button';
    title.className = 'markpad-link-preview-title';
    title.textContent = answer.title;
    title.title = 'Open ' + answer.title;
    title.addEventListener('click', () => {
      this.close();
      this.host.follow(href);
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
