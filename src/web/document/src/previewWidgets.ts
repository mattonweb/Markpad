// The widgets Live Preview draws in place of Markdown: a block or part of a line as the HTML the host rendered, a
// task's checkbox and a bullet. A pipe table has a widget of its own, in tableWidget.ts.
import type { ColorCode } from '@markpad/render';
import { type EditorView, WidgetType } from '@codemirror/view';
import { isPropertyEvent, prepareProperties } from './properties';

/** What Live Preview asks of the page around it. */
export interface PreviewHost {
  /** Draws the math, code highlighting and diagrams in a widget's HTML. */
  draw(element: HTMLElement): void;

  /** Follows a link the user Ctrl+clicked (PRD LIVE-4). */
  followLink(href: string): void;

  /** Opens an image or a diagram the user Ctrl+clicked in the viewer (PRD IMG-10, NAV-5). */
  openPicture(picture: HTMLElement): void;

  /** Loads what colors the code in a code block, highlight.js. */
  codeColors(): Promise<ColorCode>;
}

/** A block or inline widget showing HTML the host rendered and sanitized. */
export class HtmlWidget extends WidgetType {
  /**
   * Creates the widget.
   * @param html The sanitized HTML.
   * @param block Whether it stands in for whole lines.
   * @param host Draws what the HTML only describes.
   */
  constructor(
    readonly html: string,
    readonly block: boolean,
    private readonly host: PreviewHost,
  ) {
    super();
  }

  /**
   * Tells whether another widget shows the same HTML, so a new map keeps this one's DOM.
   * @param other The other widget.
   * @returns Whether they match.
   */
  override eq(other: HtmlWidget): boolean {
    return other.html === this.html && other.block === this.block;
  }

  /**
   * Builds the widget's DOM, with the rendered view's look, and makes a properties block's values editable.
   * @param view The editor.
   * @returns The element.
   */
  override toDOM(view: EditorView): HTMLElement {
    const element = document.createElement(this.block ? 'div' : 'span');
    element.className = this.block ? 'cm-lp-widget cm-lp-block markdown-body' : 'cm-lp-widget markdown-body';
    element.innerHTML = this.html;
    this.host.draw(element);
    prepareProperties(element, view);
    return element;
  }

  /** A block's height before it is drawn, so scrolling past unseen blocks stays close. */
  override get estimatedHeight(): number {
    return this.block ? 60 : -1;
  }

  /**
   * Lets the editor see clicks in the widget, which move the cursor into its source, except those on a property's
   * editable value, which properties.ts handles.
   * @param event The event.
   * @returns Whether the editor ignores it.
   */
  override ignoreEvent(event: Event): boolean {
    return isPropertyEvent(event);
  }
}

/** A task's checkbox, which toggles `[ ]` and `[x]` in the text when clicked (PRD LIVE-4). */
export class TaskWidget extends WidgetType {
  /**
   * Creates the checkbox.
   * @param checked Whether the task is done.
   */
  constructor(readonly checked: boolean) {
    super();
  }

  /**
   * Tells whether another checkbox shows the same state.
   * @param other The other checkbox.
   * @returns Whether they match.
   */
  override eq(other: TaskWidget): boolean {
    return other.checked === this.checked;
  }

  /**
   * Builds the checkbox.
   * @returns The element.
   */
  override toDOM(): HTMLElement {
    const box = document.createElement('input');
    box.type = 'checkbox';
    box.checked = this.checked;
    box.className = 'cm-lp-task';
    box.setAttribute('aria-label', this.checked ? 'Done task' : 'Task');
    return box;
  }

  /**
   * Lets the editor see clicks on the checkbox.
   * @returns Never ignore.
   */
  override ignoreEvent(): boolean {
    return false;
  }
}

/** A bullet list's marker. */
export class BulletWidget extends WidgetType {
  /**
   * Tells whether another bullet matches: every bullet does.
   * @returns Always.
   */
  override eq(): boolean {
    return true;
  }

  /**
   * Builds the bullet.
   * @returns The element.
   */
  override toDOM(): HTMLElement {
    const bullet = document.createElement('span');
    bullet.className = 'cm-lp-bullet';
    bullet.textContent = '•';
    return bullet;
  }
}
