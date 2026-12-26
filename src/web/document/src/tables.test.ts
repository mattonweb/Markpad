import { EditorState } from '@codemirror/state';
import { markdown } from '@codemirror/lang-markdown';
import { describe, expect, it } from 'vitest';
import { cellBounds, inTable, tableCommand, type TableCommand } from './tables';

/**
 * Runs a table command over a text with the cursor marked by `^`, since the pipes belong to the tables.
 * @param marked The text with its cursor marked.
 * @param command The command.
 * @returns The text after, with its selection marked by `[` and `]`, or `null` when the command did not apply.
 */
function run(marked: string, command: TableCommand): string | null {
  const cursor = marked.indexOf('^');
  const doc = marked.replace('^', '');
  const state = EditorState.create({ doc, selection: { anchor: cursor }, extensions: markdown() });
  const spec = tableCommand(state, command);
  if (spec === null) {
    return null;
  }

  const after = state.update(spec).state;
  const main = after.selection.main;
  const text = after.doc.toString();
  return text.slice(0, main.from) + '[' + text.slice(main.from, main.to) + ']' + text.slice(main.to);
}

const beds = 'Beds:\n\n|Bed|Crop|\n|-|:-:|\n|1|Le^ek|\n\nAfter.';

describe('tableCommand', () => {
  it('moves to the next cell, aligning the table and selecting the cell', () => {
    expect(run('|Bed|Crop|\n|-|-|\n|^1|Leek|', 'nextCell')).toBe(
      '| Bed | Crop |\n| --- | ---- |\n| 1   | [Leek] |',
    );
  });

  it('keeps each column alignment in the delimiter row', () => {
    expect(run(beds, 'previousCell')).toBe('Beds:\n\n| Bed | Crop |\n| --- | :--: |\n| [1]   | Leek |\n\nAfter.');
  });

  it('adds a row when Tab leaves the last cell', () => {
    expect(run(beds, 'nextCell')).toBe(
      'Beds:\n\n| Bed | Crop |\n| --- | :--: |\n| 1   | Leek |\n| []    |      |\n\nAfter.',
    );
  });

  it('moves from a row first cell to the previous row last cell', () => {
    expect(run('| A | B |\n| - | - |\n| ^1 | 2 |', 'previousCell')).toBe(
      '| A   | [B]   |\n| --- | --- |\n| 1   | 2   |',
    );
  });

  it('adds and removes rows below the header only', () => {
    expect(run('| A^ |\n| - |\n| 1 |', 'removeRow')).toBeNull();
    expect(run('| A |\n| - |\n| 1^ |\n| 2 |', 'removeRow')).toBe('| A   |\n| --- |\n| [2]   |');
    expect(run('| A^ |\n| - |\n| 1 |', 'addRow')).toBe('| A   |\n| --- |\n| []    |\n| 1   |');
  });

  it('adds and removes columns, keeping at least one', () => {
    expect(run('| A^ |\n| - |', 'addColumn')).toBe('| A   | []    |\n| --- | --- |');
    expect(run('| A^ |\n| - |', 'removeColumn')).toBeNull();
    expect(run('| A | B^ |\n| :- | -: |', 'removeColumn')).toBe('| [A]   |\n| :-- |');
  });

  it('adds a row above a body row, but none above the header', () => {
    expect(run('| A |\n| - |\n| 1^ |', 'addRowAbove')).toBe('| A   |\n| --- |\n| []    |\n| 1   |');
    expect(run('| A^ |\n| - |\n| 1 |', 'addRowAbove')).toBeNull();
  });

  it('keeps the indent of a table in a list item', () => {
    expect(run('  | A |\n  | - |\n  | 1^ |', 'addRow')).toBe('  | A   |\n  | --- |\n  | 1   |\n  | []    |');
  });

  it('adds a column left of the cursor, keeping the others alignment', () => {
    expect(run('| A | B^ |\n| - | -: |', 'addColumnLeft')).toBe('| A   | []    | B   |\n| --- | --- | --: |');
  });

  it('aligns the cursor column, and takes the alignment off when it has it', () => {
    expect(run('| A | B^ |\n| - | - |', 'alignCenter')).toBe('| A   | [B]   |\n| --- | :-: |');
    expect(run('| A | B^ |\n| - | :-: |', 'alignRight')).toBe('| A   | [B]   |\n| --- | --: |');
    expect(run('| A^ | B |\n| :- | - |', 'alignLeft')).toBe('| [A]   | B   |\n| --- | --- |');
  });

  it('deletes the table with one of the blank lines around it', () => {
    expect(run(beds, 'deleteTable')).toBe('Beds:\n\n[]After.');
    expect(run('Beds:\n| A |\n| - |\n| 1^ |\nAfter.', 'deleteTable')).toBe('Beds:\n[]After.');
    expect(run('Beds:\n\n| A |\n| - |\n| 1^ |', 'deleteTable')).toBe('Beds:\n[]');
    expect(run('| A |\n| - |\n| 1^ |', 'deleteTable')).toBe('[]');
  });

  it('fills short rows rather than dropping cells', () => {
    expect(run('| A | B |\n| - | - |\n| 1 |\n| 2 | 3 | 4^ |', 'nextCell')).toBe(
      '| A   | B   |     |\n| --- | --- | --- |\n| 1   |     |     |\n| 2   | 3   | 4   |\n| []    |     |     |',
    );
  });

  it('leaves text that is not a table alone', () => {
    expect(run('Sow beans | peas^', 'nextCell')).toBeNull();
    expect(run('```\n| A |\n| - |\n| 1^ |\n```', 'nextCell')).toBeNull();
  });
});

describe('cellBounds', () => {
  it('ignores escaped pipes and pipes in code spans', () => {
    const row = '| a \\| b | `c|d` | e |';
    expect(cellBounds(row).map(([from, to]) => row.slice(from, to).trim())).toEqual(['a \\| b', '`c|d`', 'e']);
  });

  it('reads an unclosed backtick as text', () => {
    const row = 'a ` b | c';
    expect(cellBounds(row).map(([from, to]) => row.slice(from, to).trim())).toEqual(['a ` b', 'c']);
  });
});

describe('inTable', () => {
  it('needs a delimiter row below the header', () => {
    const at = (text: string): boolean =>
      inTable(EditorState.create({ doc: text, selection: { anchor: text.length }, extensions: markdown() }));
    expect(at('| A |\n| - |\n| 1 |')).toBe(true);
    expect(at('| A |\n| 1 |')).toBe(false);
  });
});
