// Live Preview: the editor shows the session text with its syntax hidden and its blocks drawn, from the map the host
// makes with Markdig, the parser Read mode uses (docs/SDD.md section 4.4, PRD LIVE-6). The page decides nothing about
// the Markdown: every style, hidden range, widget and checkbox comes from a map, mapped forward through the edits
// made since. On the lines the cursor or selection touches, hidden syntax and widgets give way to the text (LIVE-1).
import {
  type ChangeSet,
  type EditorState,
  type Extension,
  type Range,
  StateEffect,
  StateField,
} from '@codemirror/state';
import { Decoration, type DecorationSet, EditorView, WidgetType } from '@codemirror/view';
import type { PreviewEntry } from './bridge';
import { doubleClickWords } from './clicks';
import { isPropertyEvent, prepareProperties } from './properties';

/** What Live Preview asks of the page around it. */
export interface PreviewHost {
  /** Draws the math, code highlighting and diagrams in a widget's HTML. */
  draw(element: HTMLElement): void;

  /** Follows a link the user Ctrl+clicked (PRD LIVE-4). */
  followLink(href: string): void;

  /** Opens an image or a diagram the user Ctrl+clicked in the viewer (PRD IMG-10, NAV-5). */
  openPicture(picture: HTMLElement): void;
}

/** A block or inline widget showing HTML the host rendered and sanitized. */
class HtmlWidget extends WidgetType {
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
class TaskWidget extends WidgetType {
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
class BulletWidget extends WidgetType {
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

/** The decorations of one map: styles always show; hidden syntax and widgets show except on the cursor's lines. */
interface Preview {
  readonly styles: DecorationSet;
  readonly hidden: DecorationSet;
  readonly shown: DecorationSet;
}

/** Replaces the decorations with a new map's. */
const setPreview = StateEffect.define<{ styles: DecorationSet; hidden: DecorationSet }>();

/** Hides syntax. */
const hide = Decoration.replace({});

/** Shows a bullet in place of a list marker. */
const bullet = Decoration.replace({ widget: new BulletWidget() });

/** The checkboxes, done and not. */
const tasks = [
  Decoration.replace({ widget: new TaskWidget(false) }),
  Decoration.replace({ widget: new TaskWidget(true) }),
];

/** The styles' marks, by kind, made once. */
const marks = new Map<string, Decoration>();

/**
 * Tells whether a style is drawn on whole lines rather than on characters: a quote, a callout, whose name carries
 * its kind, as `callout-tip`, or a heading, so a letter typed at a heading's end takes its size at once rather than
 * when the next map comes.
 * @param kind The style's kind, as the map names it.
 * @returns Whether it is.
 */
export function isLineStyle(kind: string): boolean {
  return kind === 'quote' || /^h[1-6]$/.test(kind) || (kind.startsWith('callout-') && kind !== 'callout-title');
}

/**
 * Gets the classes of a line style: a callout's lines take the callout's look and its kind's colors.
 * @param kind The style's kind, as the map names it.
 * @returns The classes.
 */
export function lineClassOf(kind: string): string {
  return kind.startsWith('callout-') ? 'cm-lp-callout cm-lp-' + kind : 'cm-lp-' + kind;
}

/**
 * Gets the mark for a style.
 * @param kind The style's kind, as the map names it.
 * @param href A link's or a wikilink's address, which Ctrl+click follows.
 * @returns The mark.
 */
function markOf(kind: string, href: string | undefined): Decoration {
  if (href !== undefined) {
    return Decoration.mark({ class: 'cm-lp-' + kind, attributes: { 'data-href': href } });
  }

  let mark = marks.get(kind);
  if (mark === undefined) {
    mark = Decoration.mark({ class: 'cm-lp-' + kind });
    marks.set(kind, mark);
  }

  return mark;
}

/**
 * Lists the start and end of each span of lines the selection touches.
 * @param state The editor state.
 * @returns The spans, as start and end pairs.
 */
function touched(state: EditorState): number[] {
  return state.selection.ranges.flatMap((range) => [state.doc.lineAt(range.from).from, state.doc.lineAt(range.to).to]);
}

/**
 * Drops the hidden syntax and widgets on the lines the selection touches, so those lines show their text.
 * @param hidden The hidden syntax and widgets.
 * @param state The editor state.
 * @returns What stays hidden.
 */
function shownOf(hidden: DecorationSet, state: EditorState): DecorationSet {
  const spans = touched(state);
  let shown = hidden;
  for (let index = 0; index < spans.length; index += 2) {
    const from = spans[index] ?? 0;
    const to = spans[index + 1] ?? 0;
    shown = shown.update({ filterFrom: from, filterTo: to, filter: (start, end) => end < from || start > to });
  }

  return shown;
}

/**
 * Tells whether two selections touch the same lines.
 * @param before The state before.
 * @param after The state after.
 * @returns Whether they do.
 */
function sameLines(before: EditorState, after: EditorState): boolean {
  const first = touched(before);
  const second = touched(after);
  return first.length === second.length && first.every((value, index) => value === second[index]);
}

/** Holds the newest map's decorations, maps them through each edit, and shows the cursor's lines as text. */
const preview = StateField.define<Preview>({
  create: () => ({ styles: Decoration.none, hidden: Decoration.none, shown: Decoration.none }),
  update(value, transaction) {
    let { styles, hidden } = value;
    const next = transaction.effects.find((effect) => effect.is(setPreview));
    if (next?.is(setPreview) === true) {
      ({ styles, hidden } = next.value);
    } else if (transaction.docChanged) {
      styles = styles.map(transaction.changes);
      hidden = hidden.map(transaction.changes);
    } else if (transaction.selection === undefined || sameLines(transaction.startState, transaction.state)) {
      return value;
    }

    return { styles, hidden, shown: shownOf(hidden, transaction.state) };
  },
  provide: (field) => [
    EditorView.decorations.from(field, (value) => value.styles),
    EditorView.decorations.from(field, (value) => value.shown),
  ],
});

/**
 * Adds one entry's decorations.
 * @param entry The entry.
 * @param from Where it starts in the editor's text.
 * @param to Where it ends.
 * @param state The editor state.
 * @param host Draws widgets.
 * @param into The styles and the hidden decorations to add to.
 */
function addEntry(
  entry: PreviewEntry,
  from: number,
  to: number,
  state: EditorState,
  host: PreviewHost,
  into: { styles: Range<Decoration>[]; hidden: Range<Decoration>[] },
): void {
  switch (entry[0]) {
    case 's':
      if (isLineStyle(entry[3])) {
        addLines(entry[3], from, to, state, into.styles);
      } else {
        into.styles.push(markOf(entry[3], entry[4]).range(from, to));
      }

      break;
    case 'h':
      into.hidden.push(hide.range(from, to));
      break;
    case 'm':
      into.hidden.push(bullet.range(from, to));
      break;
    case 't':
      into.hidden.push((tasks[entry[3] === 1 ? 1 : 0] ?? hide).range(from, to));
      break;
    case 'w':
      addWidget(entry[3], entry[4] === 1 && wholeLines(from, to, state), from, to, state, host, into);
      break;
  }
}

/**
 * Adds a widget, and for a block the source style on its lines, so a table, a diagram or math shows its source in
 * a fixed-width font while the cursor is in it, and a realigned table lines up (PRD LIVE-8).
 * @param html The widget's HTML.
 * @param block Whether it stands in for whole lines.
 * @param from Where it starts in the editor's text.
 * @param to Where it ends.
 * @param state The editor state.
 * @param host Draws the widget.
 * @param into The styles and the hidden decorations to add to.
 */
function addWidget(
  html: string,
  block: boolean,
  from: number,
  to: number,
  state: EditorState,
  host: PreviewHost,
  into: { styles: Range<Decoration>[]; hidden: Range<Decoration>[] },
): void {
  into.hidden.push(widgetOf(html, block, host).range(from, to));
  if (block) {
    addLines('source', from, to, state, into.styles);
  }
}

/**
 * Adds a line style to each line a range touches.
 * @param kind The style.
 * @param from Where the range starts.
 * @param to Where it ends.
 * @param state The editor state.
 * @param styles The styles to add to.
 */
function addLines(kind: string, from: number, to: number, state: EditorState, styles: Range<Decoration>[]): void {
  const line = Decoration.line({ class: lineClassOf(kind) });
  for (let position = from; position <= to; ) {
    const current = state.doc.lineAt(position);
    styles.push(line.range(current.from));
    position = current.to + 1;
  }
}

/**
 * Tells whether a range covers whole lines, which a block widget must.
 * @param from Where it starts.
 * @param to Where it ends.
 * @param state The editor state.
 * @returns Whether it does.
 */
function wholeLines(from: number, to: number, state: EditorState): boolean {
  return state.doc.lineAt(from).from === from && state.doc.lineAt(to).to === to;
}

/**
 * Makes a widget's decoration.
 * @param html The widget's HTML.
 * @param block Whether it stands in for whole lines.
 * @param host Draws what the HTML describes.
 * @returns The decoration.
 */
function widgetOf(html: string, block: boolean, host: PreviewHost): Decoration {
  return Decoration.replace({ widget: new HtmlWidget(html, block, host), block });
}

/**
 * Makes the effect that draws a map: each entry is mapped forward through the edits made since the map's version,
 * and one that an edit swallowed is dropped.
 * @param state The editor state.
 * @param entries The map's entries, against the text at its version.
 * @param changes The edits made since, or `undefined` when there are none.
 * @param host Draws widgets.
 * @returns The effect.
 */
export function previewEffect(
  state: EditorState,
  entries: readonly PreviewEntry[],
  changes: ChangeSet | undefined,
  host: PreviewHost,
): StateEffect<{ styles: DecorationSet; hidden: DecorationSet }> {
  const into = { styles: [] as Range<Decoration>[], hidden: [] as Range<Decoration>[] };
  for (const entry of entries) {
    const from = changes === undefined ? entry[1] : changes.mapPos(entry[1], 1);
    const to = changes === undefined ? entry[2] : changes.mapPos(entry[2], -1);
    if (from < to && to <= state.doc.length) {
      addEntry(entry, from, to, state, host, into);
    }
  }

  return setPreview.of({ styles: Decoration.set(into.styles, true), hidden: Decoration.set(into.hidden, true) });
}

/**
 * Toggles the task whose box starts at a position, as one character's change (PRD LIVE-4, LIVE-5).
 * @param view The editor.
 * @param position Where the box's `[` is.
 */
function toggleTask(view: EditorView, position: number): void {
  if (view.state.sliceDoc(position, position + 1) !== '[') {
    return;
  }

  const insert = view.state.sliceDoc(position + 1, position + 2) === ' ' ? 'x' : ' ';
  view.dispatch({ changes: { from: position + 1, to: position + 2, insert }, userEvent: 'input.toggle' });
}

/**
 * Handles a press in the editor: Ctrl on a link follows it, Ctrl on an image or a diagram opens it in the viewer, a
 * checkbox toggles, and a widget shows its source.
 * @param event The press.
 * @param view The editor.
 * @param host Follows links and opens images.
 * @returns Whether the press was handled, so the editor leaves it alone.
 */
function onMouseDown(event: MouseEvent, view: EditorView, host: PreviewHost): boolean {
  const target = event.target instanceof Element ? event.target : null;
  const link = event.ctrlKey ? target?.closest('[data-href], a[href]') : null;
  const picture = event.ctrlKey ? target?.closest<HTMLElement>('img, .markpad-diagram') : null;
  const box = target?.closest('.cm-lp-task');
  const widget = target?.closest('.cm-lp-widget');
  if (link !== null && link !== undefined) {
    host.followLink(link.getAttribute('data-href') ?? link.getAttribute('href') ?? '');
  } else if (picture !== null && picture !== undefined) {
    host.openPicture(picture);
  } else if (box !== null && box !== undefined) {
    toggleTask(view, view.posAtDOM(box));
  } else if (widget !== null && widget !== undefined) {
    view.dispatch({ selection: { anchor: view.posAtDOM(widget) } });
    view.focus();
  } else {
    return false;
  }

  event.preventDefault();
  return true;
}

/**
 * Gets the Live Preview extensions: the decorations, the clicks on checkboxes, links and widgets, double-click on a
 * word, and the classes that give the editor the rendered view's look.
 * @param host Draws widgets and follows links.
 * @returns The extensions.
 */
export function livePreview(host: PreviewHost): Extension {
  return [
    preview,
    doubleClickWords(),
    EditorView.domEventHandlers({ mousedown: (event, view) => onMouseDown(event, view, host) }),
    EditorView.editorAttributes.of({ class: 'cm-live-preview markdown-body' }),
  ];
}
