// What Live Preview shows and hides: one map's decorations, mapped forward through each edit, less the ones on the
// lines the selection touches, which show their text (PRD LIVE-1). A table is the exception (LIVE-13): it stays drawn
// while the cursor is in it, since its cells are edited in place, until its source is asked for.
import { type EditorState, type Range, StateEffect, StateField, type Transaction } from '@codemirror/state';
import { Decoration, type DecorationSet, EditorView } from '@codemirror/view';
import type { TextRange } from './tableCells';

/** The decorations of one map: styles always show; hidden syntax and widgets show except on the cursor's lines. */
interface Preview {
  readonly styles: DecorationSet;
  readonly hidden: DecorationSet;
  readonly shown: DecorationSet;

  /** The table shown as its source, if any. */
  readonly source: TextRange | undefined;

  /** Whether the last edit typed Markdown, rather than inserting a table or editing a cell. */
  readonly typed: boolean;
}

/** Replaces the decorations with a new map's. */
export const setPreview = StateEffect.define<{ styles: DecorationSet; hidden: DecorationSet }>();

/** Shows the source of the table at a position, or with `undefined` draws the table shown as its source again. */
export const showTableSource = StateEffect.define<number | undefined>();

/** The edits that leave a table drawn: commands, pastes, a cell's own edits, and undoing any of them. */
const drawnEdits = ['input.format', 'input.table', 'input.complete', 'input.paste', 'input.type.cell', 'undo', 'redo'];

/** The events that put the selection on text the user has to see: a match of Find, and the next one after Replace. */
const searchEvents = ['select.search', 'input.replace'];

/**
 * Lists the start and end of each span of lines the selection touches.
 * @param state The editor state.
 * @returns The spans.
 */
function touched(state: EditorState): TextRange[] {
  return state.selection.ranges.map((range) => ({
    from: state.doc.lineAt(range.from).from,
    to: state.doc.lineAt(range.to).to,
  }));
}

/**
 * Tells whether two ranges share a position, their ends included.
 * @param first One range.
 * @param second The other.
 * @returns Whether they do.
 */
function meet(first: TextRange, second: TextRange): boolean {
  return first.from <= second.to && first.to >= second.from;
}

/**
 * Tells whether a decoration draws a pipe table.
 * @param decoration The decoration.
 * @returns Whether it does.
 */
function isTable(decoration: Decoration): boolean {
  return (decoration.spec as { table?: boolean }).table === true;
}

/**
 * Finds the drawn table that holds a range.
 * @param hidden The hidden syntax and widgets.
 * @param range The range.
 * @returns The table's range, or `undefined` when no table holds the whole of it.
 */
function tableHolding(hidden: DecorationSet, range: TextRange): TextRange | undefined {
  let found: TextRange | undefined;
  hidden.between(range.from, range.to, (from, to, decoration) => {
    if (isTable(decoration) && from <= range.from && to >= range.to) {
      found = { from, to };
    }
  });
  return found;
}

/**
 * Finds the first drawn table that shares a position with a range.
 * @param hidden The hidden syntax and widgets.
 * @param range The range.
 * @returns The table's range, or `undefined` when there is none.
 */
function tableMeeting(hidden: DecorationSet, range: TextRange): TextRange | undefined {
  let found: TextRange | undefined;
  hidden.between(range.from, range.to, (from, to, decoration) => {
    found ??= isTable(decoration) ? { from, to } : undefined;
  });
  return found;
}

/**
 * Drops the hidden syntax and widgets on the lines the selection touches, so those lines show their text, except a
 * table not shown as its source.
 * @param hidden The hidden syntax and widgets.
 * @param source The table shown as its source.
 * @param state The editor state.
 * @returns What stays hidden.
 */
function shownOf(hidden: DecorationSet, source: TextRange | undefined, state: EditorState): DecorationSet {
  let shown = hidden;
  for (const span of touched(state)) {
    shown = shown.update({
      filterFrom: span.from,
      filterTo: span.to,
      filter: (from, to, decoration) =>
        !meet({ from, to }, span) || (isTable(decoration) && (source === undefined || !meet({ from, to }, source))),
    });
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
  return (
    first.length === second.length &&
    first.every((span, index) => span.from === second[index]?.from && span.to === second[index]?.to)
  );
}

/**
 * Takes the blank lines an edit added at a table's start or end out of its widget, which would otherwise hide them,
 * and the cursor on them, until the next map.
 * @param hidden The hidden syntax and widgets, mapped through the edit.
 * @param transaction The edit.
 * @returns The hidden syntax and widgets.
 */
function trimTables(hidden: DecorationSet, transaction: Transaction): DecorationSet {
  const doc = transaction.state.doc;
  const trimmed: Range<Decoration>[] = [];
  const old = new Set<number>();
  transaction.changes.iterChangedRanges((_fromBefore, _toBefore, changedFrom, changedTo) => {
    hidden.between(changedFrom, changedTo, (from, to, decoration) => {
      let first = doc.lineAt(from);
      let last = doc.lineAt(to);
      while (first.number < last.number && first.text.trim() === '') {
        first = doc.line(first.number + 1);
      }

      while (last.number > first.number && last.text.trim() === '') {
        last = doc.line(last.number - 1);
      }

      const start = Math.max(from, first.from);
      const end = Math.min(to, last.to);
      if (isTable(decoration) && (start !== from || end !== to) && !old.has(from)) {
        old.add(from);
        trimmed.push(decoration.range(start, end));
      }
    });
  });
  return trimmed.length === 0
    ? hidden
    : hidden.update({ filter: (from, _to, decoration) => !(isTable(decoration) && old.has(from)), add: trimmed, sort: true });
}

/**
 * Decides which table shows its source after a transaction: the one asked for, the one a search found text in, or
 * one being typed as Markdown, whose typing must not turn into editing a cell partway. It ends when the selection
 * leaves the table's lines.
 * @param before What showed before, mapped through the transaction's edit.
 * @param hidden The hidden syntax and widgets now.
 * @param transaction The transaction.
 * @returns The table's range, or `undefined` when every table is drawn.
 */
function sourceAfter(before: Preview, hidden: DecorationSet, transaction: Transaction): TextRange | undefined {
  const state = transaction.state;
  const main = state.selection.main;
  const asked = transaction.effects.find((effect) => effect.is(showTableSource));
  const mapped = hidden !== before.hidden;
  let source = before.source;
  if (asked?.is(showTableSource) === true) {
    source = asked.value === undefined ? undefined : tableHolding(hidden, { from: asked.value, to: asked.value });
  } else if (searchEvents.some((event) => transaction.isUserEvent(event))) {
    source = tableHolding(hidden, main) ?? source;
  } else if (mapped && source !== undefined) {
    source = tableMeeting(hidden, source) ?? source;
  } else if (mapped && before.typed && tableHolding(before.hidden, main) === undefined) {
    source = tableHolding(hidden, main);
  }

  return source !== undefined && touched(state).some((span) => meet(span, source)) ? source : undefined;
}

/**
 * Maps what shows through a transaction's edit.
 * @param value What showed before.
 * @param transaction The transaction.
 * @returns What shows after it, before any new map.
 */
function edited(value: Preview, transaction: Transaction): Preview {
  if (!transaction.docChanged) {
    return value;
  }

  const { changes } = transaction;
  const source = value.source;
  return {
    ...value,
    styles: value.styles.map(changes),
    hidden: trimTables(value.hidden.map(changes), transaction),
    source: source && { from: changes.mapPos(source.from, -1), to: changes.mapPos(source.to, 1) },
    typed: !drawnEdits.some((event) => transaction.isUserEvent(event)),
  };
}

/** Holds the newest map's decorations, maps them through each edit, and shows the cursor's lines as text. */
export const preview = StateField.define<Preview>({
  create: () => ({
    styles: Decoration.none,
    hidden: Decoration.none,
    shown: Decoration.none,
    source: undefined,
    typed: false,
  }),
  update(value, transaction) {
    const moved = transaction.selection !== undefined && !sameLines(transaction.startState, transaction.state);
    const searched = searchEvents.some((event) => transaction.isUserEvent(event));
    const asked = transaction.effects.some((effect) => effect.is(setPreview) || effect.is(showTableSource));
    if (!transaction.docChanged && !moved && !searched && !asked) {
      return value;
    }

    const before = edited(value, transaction);
    const next = transaction.effects.find((effect) => effect.is(setPreview));
    const { styles, hidden } = next?.is(setPreview) === true ? next.value : before;
    const source = sourceAfter(before, hidden, transaction);
    return { styles, hidden, shown: shownOf(hidden, source, transaction.state), source, typed: before.typed };
  },
  provide: (field) => [
    EditorView.decorations.from(field, (value) => value.styles),
    EditorView.decorations.from(field, (value) => value.shown),
  ],
});

/**
 * Finds the drawn table that holds a range of the text. A table shown as its source is not one.
 * @param state The editor state.
 * @param range The range.
 * @returns The table's range, or `undefined`; always `undefined` outside Live Preview.
 */
export function drawnTable(state: EditorState, range: TextRange): TextRange | undefined {
  const value = state.field(preview, false);
  const table = value === undefined ? undefined : tableHolding(value.hidden, range);
  return table !== undefined && value?.source !== undefined && meet(table, value.source) ? undefined : table;
}

/**
 * Finds the drawn table the main selection is inside, whose cell the cursor is in. A selection that reaches past the
 * table is in none.
 * @param state The editor state.
 * @returns The table's range, or `undefined`.
 */
export function selectedTable(state: EditorState): TextRange | undefined {
  return drawnTable(state, state.selection.main);
}

/**
 * Tells whether the main selection is in a table shown as its source.
 * @param state The editor state.
 * @returns Whether it is.
 */
export function inTableSource(state: EditorState): boolean {
  return state.field(preview, false)?.source !== undefined;
}
