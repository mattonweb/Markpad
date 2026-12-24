// The picture viewer (PRD IMG-10): an image opens over the page at its own size, or shrunk to fit the window, and
// zooms with the wheel, the keys or the buttons, pans by dragging, and closes with Escape, the close button or a
// click beside it. It shows any element with a size, so a diagram opens in it too (PRD NAV-5), with buttons of its
// own to save it. Where the picture is drawn is worked out in framing.ts.
import { caught } from './errors';
import {
  centered,
  fitScale,
  type Framing,
  keptInView,
  type Point,
  type Size,
  toggledScale,
  zoomedAt,
  zoomStep,
} from './framing';
import './viewer.css';

/** How far, in pixels, the pointer may move before a press on the backdrop is a drag rather than a click. */
const dragPixels = 4;

/** How far an arrow key pans, in pixels. */
const panPixels = 40;

/** A button the viewer shows for one picture, such as saving a diagram. */
export interface ViewerAction {
  /** What the button shows. */
  readonly text: string;

  /** What it does, for its tooltip and a screen reader. */
  readonly name: string;

  /** What a click does. */
  readonly act: () => void;
}

/** A press in progress: where it started, and the framing then. */
interface Drag {
  readonly start: Point;
  readonly from: Framing;
  readonly onPicture: boolean;
}

/** The one viewer, hidden until a picture opens in it. */
export class Viewer {
  private readonly element = document.createElement('div');
  private readonly stage = document.createElement('div');
  private readonly percent = document.createElement('button');
  private readonly closeButton = document.createElement('button');
  private readonly actions = document.createElement('div');
  private picture: HTMLElement | undefined;
  private size: Size = { width: 0, height: 0 };
  private framing: Framing = { scale: 1, x: 0, y: 0 };
  private drag: Drag | undefined;
  private returnFocus: Element | null = null;

  /** Creates the viewer, hidden, at the end of the page. */
  constructor() {
    this.element.className = 'markpad-viewer';
    this.element.hidden = true;
    this.element.setAttribute('role', 'dialog');
    this.element.setAttribute('aria-modal', 'true');
    this.stage.className = 'markpad-viewer-stage';
    const bar = document.createElement('div');
    bar.className = 'markpad-viewer-bar';
    this.actions.className = 'markpad-viewer-actions';
    bar.append(
      this.button(document.createElement('button'), '−', 'Zoom out', () => this.zoomBy(1 / zoomStep)),
      this.button(this.percent, '100%', 'Actual size or fit to window', () => this.toggle(this.middle())),
      this.button(document.createElement('button'), '+', 'Zoom in', () => this.zoomBy(zoomStep)),
      this.actions,
      this.button(this.closeButton, '✕', 'Close', () => this.close()),
    );
    this.element.append(this.stage, bar);
    document.body.append(this.element);
    this.stage.addEventListener('pointerdown', (event) => this.press(event));
    this.stage.addEventListener('pointermove', (event) => this.move(event));
    this.stage.addEventListener('pointerup', (event) => this.release(event));
    this.stage.addEventListener('dblclick', (event) => this.toggle(this.pointIn(event)));
    // On the window, while capturing, so the viewer has the wheel and the keys before the page sends them to the host
    // as the document's zoom and other shortcuts.
    window.addEventListener('wheel', (event) => this.wheel(event), { capture: true, passive: false });
    window.addEventListener('keydown', (event) => this.key(event), { capture: true });
    window.addEventListener('resize', () => this.refit());
  }

  /** Whether a picture is open. */
  get isOpen(): boolean {
    return !this.element.hidden;
  }

  /**
   * Opens an image at full size, once it has loaded. An image that cannot be drawn does not open.
   * @param source The image clicked on the page.
   */
  async showImage(source: HTMLImageElement): Promise<void> {
    const image = new Image();
    image.src = source.currentSrc || source.src;
    image.alt = source.alt;
    try {
      await image.decode();
    } catch (error) {
      caught('opening an image', error);
      return;
    }

    this.show(image, { width: image.naturalWidth, height: image.naturalHeight }, source.alt || 'Image');
  }

  /**
   * Opens a picture, at its own size or shrunk to fit.
   * @param picture The element to show, which the viewer now owns.
   * @param size Its own size, in CSS pixels.
   * @param label What it is, for a screen reader.
   * @param actions The buttons of its own the bar shows, before Close.
   */
  show(picture: HTMLElement, size: Size, label: string, actions: readonly ViewerAction[] = []): void {
    this.returnFocus = this.isOpen ? this.returnFocus : document.activeElement;
    picture.classList.add('markpad-viewer-picture');
    picture.style.width = `${size.width}px`;
    picture.style.height = `${size.height}px`;
    this.picture = picture;
    this.size = size;
    this.stage.replaceChildren(picture);
    this.actions.replaceChildren(
      ...actions.map((action) => this.button(document.createElement('button'), action.text, action.name, action.act)),
    );
    this.element.setAttribute('aria-label', label);
    this.element.hidden = false;
    document.documentElement.classList.add('markpad-viewing');
    this.frame(centered(fitScale(size, this.area()), size, this.area()));
    this.closeButton.focus();
  }

  /** Closes the viewer, and gives the focus back to where it was. */
  close(): void {
    if (!this.isOpen) {
      return;
    }

    this.element.hidden = true;
    this.stage.replaceChildren();
    this.actions.replaceChildren();
    this.picture = undefined;
    this.drag = undefined;
    document.documentElement.classList.remove('markpad-viewing');
    if (this.returnFocus instanceof HTMLElement) {
      this.returnFocus.focus({ preventScroll: true });
    }
  }

  /**
   * Sets up one of the bar's buttons.
   * @param button The button.
   * @param text What it shows.
   * @param name What it does, for its tooltip and a screen reader.
   * @param act What a click does.
   * @returns The button.
   */
  private button(button: HTMLButtonElement, text: string, name: string, act: () => void): HTMLButtonElement {
    button.type = 'button';
    button.textContent = text;
    button.title = name;
    button.setAttribute('aria-label', name);
    button.addEventListener('click', act);
    return button;
  }

  /**
   * Draws the picture with a framing, and shows its scale.
   * @param framing The framing.
   */
  private frame(framing: Framing): void {
    this.framing = framing;
    if (this.picture !== undefined) {
      this.picture.style.transform = `translate(${framing.x}px, ${framing.y}px) scale(${framing.scale})`;
    }

    this.percent.textContent = `${Math.round(framing.scale * 100)}%`;
  }

  /**
   * Gets the area the picture is shown in.
   * @returns Its size.
   */
  private area(): Size {
    return { width: this.stage.clientWidth, height: this.stage.clientHeight };
  }

  /**
   * Gets the middle of the area, which the keys and buttons zoom about.
   * @returns The point.
   */
  private middle(): Point {
    const area = this.area();
    return { x: area.width / 2, y: area.height / 2 };
  }

  /**
   * Gets where the pointer is in the area.
   * @param event A mouse or pointer event.
   * @returns The point.
   */
  private pointIn(event: MouseEvent): Point {
    const box = this.stage.getBoundingClientRect();
    return { x: event.clientX - box.left, y: event.clientY - box.top };
  }

  /**
   * Zooms about the middle of the area by a factor.
   * @param factor The factor.
   */
  private zoomBy(factor: number): void {
    this.frame(zoomedAt(this.framing, this.framing.scale * factor, this.middle(), this.size, this.area()));
  }

  /**
   * Switches between the picture's own size and the scale it opened at, about a point.
   * @param point The point.
   */
  private toggle(point: Point): void {
    const scale = toggledScale(this.framing.scale, this.size, this.area());
    this.frame(zoomedAt(this.framing, scale, point, this.size, this.area()));
  }

  /** Keeps the picture in view when the window changes size. */
  private refit(): void {
    if (this.isOpen) {
      this.frame(zoomedAt(this.framing, this.framing.scale, this.middle(), this.size, this.area()));
    }
  }

  /**
   * Zooms about the pointer with the wheel, with Ctrl or without, smoothly for a touchpad's small turns.
   * @param event The wheel turn.
   */
  private wheel(event: WheelEvent): void {
    if (!this.isOpen) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
    const pixels = event.deltaMode === WheelEvent.DOM_DELTA_LINE ? event.deltaY * 16 : event.deltaY;
    const scale = this.framing.scale * Math.exp(-pixels / 500);
    this.frame(zoomedAt(this.framing, scale, this.pointIn(event), this.size, this.area()));
  }

  /**
   * Takes the viewer's keys: Escape closes, plus and minus zoom, 0 fits, 1 shows the picture's own size, and the
   * arrows pan. Tab stays among the bar's buttons. Other keys, such as Ctrl+W, go on to the page.
   * @param event The key press.
   */
  private key(event: KeyboardEvent): void {
    if (!this.isOpen || event.altKey) {
      return;
    }

    if (!this.act(event.key, event.shiftKey)) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
  }

  /**
   * Does what a key asks.
   * @param key The key.
   * @param shift Whether Shift was held, which sends Tab backwards.
   * @returns Whether the key was the viewer's.
   */
  private act(key: string, shift: boolean): boolean {
    const keys: Record<string, () => void> = {
      Escape: () => this.close(),
      '+': () => this.zoomBy(zoomStep),
      '=': () => this.zoomBy(zoomStep),
      '-': () => this.zoomBy(1 / zoomStep),
      '0': () => this.frame(centered(fitScale(this.size, this.area()), this.size, this.area())),
      '1': () => this.frame(zoomedAt(this.framing, 1, this.middle(), this.size, this.area())),
      ArrowLeft: () => this.panBy(panPixels, 0),
      ArrowRight: () => this.panBy(-panPixels, 0),
      ArrowUp: () => this.panBy(0, panPixels),
      ArrowDown: () => this.panBy(0, -panPixels),
      Tab: () => this.cycleFocus(shift ? -1 : 1),
    };
    const action = keys[key];
    action?.();
    return action !== undefined;
  }

  /**
   * Moves the picture.
   * @param x How far across.
   * @param y How far down.
   */
  private panBy(x: number, y: number): void {
    const moved = { scale: this.framing.scale, x: this.framing.x + x, y: this.framing.y + y };
    this.frame(keptInView(moved, this.size, this.area()));
  }

  /**
   * Moves the focus to the next or previous button of the bar, round from the last to the first.
   * @param step 1 for the next, -1 for the previous.
   */
  private cycleFocus(step: number): void {
    const buttons = [...this.element.querySelectorAll('button')];
    const index = buttons.indexOf(document.activeElement as HTMLButtonElement);
    buttons.at((index + step) % buttons.length)?.focus();
  }

  /**
   * Starts a drag, or a click on the backdrop.
   * @param event The press.
   */
  private press(event: PointerEvent): void {
    if (event.button !== 0) {
      return;
    }

    this.stage.setPointerCapture(event.pointerId);
    const onPicture = this.picture?.contains(event.target as Node) === true;
    this.drag = { start: { x: event.clientX, y: event.clientY }, from: this.framing, onPicture };
  }

  /**
   * Pans the picture with the pointer.
   * @param event The move.
   */
  private move(event: PointerEvent): void {
    if (this.drag === undefined) {
      return;
    }

    const { start, from } = this.drag;
    const moved = { scale: from.scale, x: from.x + event.clientX - start.x, y: from.y + event.clientY - start.y };
    this.frame(keptInView(moved, this.size, this.area()));
  }

  /**
   * Ends a drag. A press on the backdrop that did not move closes the viewer.
   * @param event The release.
   */
  private release(event: PointerEvent): void {
    const drag = this.drag;
    this.drag = undefined;
    if (drag === undefined || drag.onPicture || event.detail > 1) {
      return;
    }

    const moved = Math.max(Math.abs(event.clientX - drag.start.x), Math.abs(event.clientY - drag.start.y));
    if (moved <= dragPixels) {
      this.close();
    }
  }
}
