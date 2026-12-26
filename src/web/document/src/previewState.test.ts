import { EditorState, type TransactionSpec } from '@codemirror/state';
import { markdown } from '@codemirror/lang-markdown';
import { describe, expect, it } from 'vitest';
import type { PreviewEntry } from './bridge';
import { insertBlocks } from './paste';
import { livePreview, previewEffect, type PreviewHost } from './preview';
import { inTableSource, selectedTable, showTableSource } from './previewState';
import { cellBeside, nearestCell } from './tablePress';

const host: PreviewHost = {
  draw: () => undefined,
  followLink: () => undefined,
  openPicture: () => undefined,
  codeColors: () => Promise.resolve(() => []),
};
const html = '<table><thead><tr><th>A</th></tr></thead><tbody><tr><td>1</td></tr></tbody></table>';
const table = '| A |\n|---|\n| 1 |';
const text = `Top\n\n${table}\n\nEnd`;
const start = 5;
const end = start + table.length;
const drawing: PreviewEntry[] = [['w', start, end, html, 1]];

/**
 * Makes a Live Preview state with the table drawn.
 * @param cursor Where the cursor is.
 * @returns The state.
 */
function drawn(cursor: number): EditorState {
  const state = EditorState.create({ doc: text, selection: { anchor: cursor }, extensions: [markdown(), livePreview(host)] });
  return state.update({ effects: previewEffect(state, drawing, undefined, host) }).state;
}

/**
 * Applies transactions one after another.
 * @param state The state.
 * @param specs The transactions.
 * @returns The state after them.
 */
function run(state: EditorState, ...specs: TransactionSpec[]): EditorState {
  return specs.reduce((current, spec) => current.update(spec).state, state);
}

describe('selectedTable', () => {
  it('keeps the table drawn with the cursor in it', () => {
    expect(selectedTable(drawn(start + 2))).toEqual({ from: start, to: end });
    expect(selectedTable(drawn(0))).toBeUndefined();
  });

  it('is none for a selection that reaches past the table', () => {
    expect(selectedTable(run(drawn(0), { selection: { anchor: 0, head: start + 2 } }))).toBeUndefined();
  });

  it('shows the source when asked, until the cursor leaves', () => {
    const shown = run(drawn(start + 2), { effects: showTableSource.of(start) });
    expect([inTableSource(shown), selectedTable(shown)]).toEqual([true, undefined]);
    const left = run(shown, { selection: { anchor: 0 } });
    expect(inTableSource(left)).toBe(false);
    expect(selectedTable(run(left, { selection: { anchor: start + 2 } }))).toBeDefined();
  });

  it('draws the table again when asked', () => {
    const state = run(drawn(start + 2), { effects: showTableSource.of(start) }, { effects: showTableSource.of(undefined) });
    expect(selectedTable(state)).toBeDefined();
  });

  it('shows the source of a table a search found text in', () => {
    const selection = { anchor: start + 2, head: start + 3 };
    expect(inTableSource(run(drawn(0), { selection, userEvent: 'select.search' }))).toBe(true);
    expect(inTableSource(run(drawn(0), { selection, userEvent: 'select' }))).toBe(false);
  });

  it('shows the source of a table being typed, and draws one a command inserted', () => {
    const typed = (userEvent: string): EditorState => {
      const before = EditorState.create({ doc: '', extensions: livePreview(host) });
      const state = run(before, { changes: { from: 0, insert: table }, selection: { anchor: table.length }, userEvent });
      return run(state, { effects: previewEffect(state, [['w', 0, table.length, html, 1]], undefined, host) });
    };
    expect(inTableSource(typed('input.type'))).toBe(true);
    expect(inTableSource(typed('input.format'))).toBe(false);
  });

  it('leaves a line added below the table out of it', () => {
    const state = run(drawn(start + 2), { changes: { from: end, insert: '\n' }, selection: { anchor: end + 1 } });
    expect(selectedTable(state)).toBeUndefined();
    expect(selectedTable(run(state, { selection: { anchor: end } }))).toEqual({ from: start, to: end });
  });

  it('stays in the source once a map has drawn the table being typed', () => {
    const typed = run(drawn(start + 2), { effects: showTableSource.of(start) }, { changes: { from: start + 2, insert: 'x' } });
    const again = previewEffect(typed, [['w', start, end + 1, html, 1]], undefined, host);
    expect(inTableSource(run(typed, { effects: again }))).toBe(true);
  });
});

describe('a cell being edited', () => {
  it('puts pasted blocks below the table', () => {
    const state = drawn(start + 2);
    expect(run(state, insertBlocks(state, 'New')).doc.toString()).toBe(`Top\n\n${table}\n\nNew\n\nEnd`);
  });

  it('gives a click on a cell a short row leaves out the last cell it writes', () => {
    expect(nearestCell(drawn(0), start, { row: 1, column: 3 })).toEqual({ from: end - 3, to: end - 2 });
    expect(nearestCell(drawn(0), 0, { row: 0, column: 0 })).toBeUndefined();
  });

  it('is reached by the arrow keys from the lines around the table', () => {
    expect(cellBeside(drawn(start - 1), 1, false)).toBe(start + 2);
    expect(cellBeside(drawn(start - 1), 1, true)).toBe(start + 2);
    expect(cellBeside(drawn(end + 1), -1, false)).toBe(end - 3);
    expect(cellBeside(drawn(end + 1), -1, true)).toBe(end - 2);
    expect(cellBeside(drawn(0), 1, false)).toBeUndefined();
    expect(cellBeside(drawn(1), 1, true)).toBeUndefined();
  });
});
