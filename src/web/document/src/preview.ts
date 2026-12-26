// Live Preview: the editor shows the session text with its syntax hidden and its blocks drawn, from the map the host
// makes with Markdig, the parser Read mode uses (docs/SDD.md section 4.4, PRD LIVE-6). The page decides nothing about
// the Markdown: every style, hidden range, widget and checkbox comes from a map, mapped forward through the edits
// made since. On the lines the cursor or selection touches, hidden syntax and widgets give way to the text (LIVE-1);
// previewState.ts decides which.
import type { ChangeSet, EditorState, Extension, Range, StateEffect } from '@codemirror/state';
import { Decoration, EditorView } from '@codemirror/view';
import type { PreviewEntry } from './bridge';
import { editCells } from './cellEditor';
import { doubleClickWords } from './clicks';
import { type CodeBlock, codeBlockOf, codeBoxes, setCodeBlocks, withLastLine } from './codeBlocks';
import { codeColors } from './codeColors';
import { codeCopyButtons } from './codeCopy';
import { codeArrows } from './codeKeys';
import { preview, setPreview } from './previewState';
import { BulletWidget, HtmlWidget, type PreviewHost, TaskWidget } from './previewWidgets';
import { pipeTable } from './tableCells';
import { pressTable } from './tablePress';
import { TableWidget } from './tableWidget';
import { taskAt, taskEdit } from './tasks';

export type { PreviewHost } from './previewWidgets';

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
  const table = block && html.startsWith('<table') && pipeTable(state, { from, to }) !== undefined;
  const decoration = table ? tableOf(html, state.sliceDoc(from, to), host) : widgetOf(html, block, host);
  into.hidden.push(decoration.range(from, to));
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
 * Makes a pipe table's decoration, which previewState.ts keeps drawn while the cursor is in it.
 * @param html The table's HTML.
 * @param source The table's text.
 * @param host Draws what the HTML describes.
 * @returns The decoration.
 */
function tableOf(html: string, source: string, host: PreviewHost): Decoration {
  return Decoration.replace({ widget: new TableWidget(html, source, host), block: true, table: true });
}

/**
 * Finds where an entry is after the edits made since its map. A block table or code block keeps to whole lines, so
 * text added at the very start or end of its lines, as in a last cell with no pipe after it, stays part of it.
 * @param state The editor state.
 * @param entry The entry.
 * @param changes The edits.
 * @returns Where it starts and ends.
 */
function movedBy(state: EditorState, entry: PreviewEntry, changes: ChangeSet): [number, number] {
  const from = changes.mapPos(entry[1], 1);
  const to = changes.mapPos(entry[2], -1);
  const whole = entry[0] === 'w' && entry[4] === 1 && /^<(?:table|pre)\b/.test(entry[3]) && from < to;
  return whole ? [state.doc.lineAt(from).from, state.doc.lineAt(to).to] : [from, to];
}

/**
 * Reads the code block an entry draws, when it has lines of its own. One that shares a line with a quote's or a list's
 * marker stays a widget, whose source shows on a click.
 * @param entry The entry.
 * @param from Where it starts in the editor's text.
 * @param to Where it ends.
 * @param state The editor state.
 * @returns The block, or `undefined` for anything else.
 */
function codeBlockIn(entry: PreviewEntry, from: number, to: number, state: EditorState): CodeBlock | undefined {
  if (entry[0] !== 'w' || entry[4] !== 1 || !wholeLines(from, to, state)) {
    return undefined;
  }

  const block = codeBlockOf(entry[3], state.sliceDoc(from, to), from);
  return block && withLastLine(state.doc, block);
}

/**
 * Makes the effects that draw a map: each entry is mapped forward through the edits made since the map's version,
 * and one that an edit swallowed is dropped. A code block becomes a box around its own text, not a widget.
 * @param state The editor state.
 * @param entries The map's entries, against the text at its version.
 * @param changes The edits made since, or `undefined` when there are none.
 * @param host Draws widgets.
 * @returns The effects, one for the code blocks and one for the rest.
 */
export function previewEffect(
  state: EditorState,
  entries: readonly PreviewEntry[],
  changes: ChangeSet | undefined,
  host: PreviewHost,
): StateEffect<unknown>[] {
  const into = { styles: [] as Range<Decoration>[], hidden: [] as Range<Decoration>[] };
  const blocks: CodeBlock[] = [];
  for (const entry of entries) {
    const [from, to] = changes === undefined ? [entry[1], entry[2]] : movedBy(state, entry, changes);
    if (from >= to || to > state.doc.length) {
      continue;
    }

    const block = codeBlockIn(entry, from, to, state);
    if (block !== undefined) {
      blocks.push(block);
    } else {
      addEntry(entry, from, to, state, host, into);
    }
  }

  return [
    setPreview.of({ styles: Decoration.set(into.styles, true), hidden: Decoration.set(into.hidden, true) }),
    setCodeBlocks.of(blocks),
  ];
}

/**
 * Toggles the task whose box starts at a position, as one character's change (PRD LIVE-4, LIVE-5).
 * @param view The editor.
 * @param position Where the box's `[` is.
 */
function toggleTask(view: EditorView, position: number): void {
  const done = taskAt(view.state, position);
  if (done !== undefined) {
    view.dispatch(taskEdit(position, !done));
  }
}

/**
 * Handles a press in the editor: Ctrl on a link follows it, Ctrl on an image or a diagram opens it in the viewer, a
 * checkbox toggles, a table's cell opens for editing (PRD LIVE-13), and any other widget shows its source. A code block is text, so the
 * editor puts the cursor on the character pressed (PRD LIVE-14).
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
  } else if (target !== null && pressTable(event, target, view)) {
    view.focus();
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
    codeBoxes(),
    codeColors(() => host.codeColors()),
    codeCopyButtons(),
    editCells(),
    codeArrows(),
    doubleClickWords(),
    EditorView.domEventHandlers({ mousedown: (event, view) => onMouseDown(event, view, host) }),
    EditorView.editorAttributes.of({ class: 'cm-live-preview markdown-body' }),
  ];
}
