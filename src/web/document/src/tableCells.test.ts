import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { cellRange, escapePipes, pipeTable, writeCell } from './tableCells';

/**
 * Writes a cell of a table that is the whole text.
 * @param doc The table.
 * @param row The cell's row, the header being 0.
 * @param column The cell's column.
 * @param text The new text.
 * @returns The text after, with how many characters the change replaced and wrote.
 */
function write(doc: string, row: number, column: number, text: string): { after: string; touched: number } {
  const state = EditorState.create({ doc });
  const table = pipeTable(state, { from: 0, to: doc.length });
  const changes = table === undefined ? [] : writeCell(table, { row, column }, text);
  const touched = changes.reduce((sum, change) => sum + change.to - change.from + change.insert.length, 0);
  return { after: state.update({ changes }).state.doc.toString(), touched };
}

describe('writeCell', () => {
  it('changes only the cell in a table that is not lined up', () => {
    expect(write('|Bed|Crop|\n|-|-|\n|1|Leek|', 1, 1, 'Leeks')).toEqual({
      after: '|Bed|Crop|\n|-|-|\n|1|Leeks|',
      touched: 1,
    });
  });

  it('keeps a table that is lined up lined up, as it grows and shrinks', () => {
    const table = '| Bed | Crop |\n| --- | ---- |\n| 1   | Leek |';
    const grown = '| Bed | Crop   |\n| --- | ------ |\n| 1   | Carrot |';
    expect(write(table, 1, 1, 'Carrot').after).toBe(grown);
    expect(write(grown, 1, 1, 'Leek').after).toBe(table);
  });

  it('changes nothing when the text is already there', () => {
    expect(write('| A |\n|-|\n| 1 |', 1, 0, ' 1 ').touched).toBe(0);
  });

  it('writes and empties cells without outer pipes', () => {
    expect(write('A | B\n-|-\n1 | 2', 1, 1, '3').after).toBe('A | B\n-|-\n1 | 3');
    expect(write('A | B\n-|-\n1 | 2', 1, 0, '').after).toBe('A | B\n-|-\n|  | 2 |');
  });

  it('writes into an empty cell between its spaces', () => {
    expect(write('| A | B |\n|-|-|\n|  | 2 |', 1, 0, 'x').after).toBe('| A | B |\n|-|-|\n| x | 2 |');
    expect(write('|A|B|\n|-|-|\n||2|', 1, 0, 'x').after).toBe('|A|B|\n|-|-|\n|x|2|');
  });

  it('escapes a pipe that would end the cell, but not one already escaped or in code', () => {
    expect(write('|A|B|\n|-|-|\n|1|2|', 1, 0, 'a|b').after).toBe('|A|B|\n|-|-|\n|a\\|b|2|');
    expect(write('|A|B|\n|-|-|\n|1|2|', 1, 0, 'a\\|b').after).toBe('|A|B|\n|-|-|\n|a\\|b|2|');
    expect(write('|A|B|\n|-|-|\n|1|2|', 1, 0, '`a|b`').after).toBe('|A|B|\n|-|-|\n|`a|b`|2|');
  });

  it('keeps an open code span from taking in the next cell', () => {
    const { after } = write('| A | B |\n|-|-|\n| 1 | don`t |', 1, 0, '`x');
    expect(after).toBe('| A | B |\n|-|-|\n| \\`x | don`t |');
  });

  it('adds the cells a short row leaves out', () => {
    expect(write('|A|B|C|\n|-|-|-|\n|1|', 1, 2, 'x').after).toBe('|A|B|C|\n|-|-|-|\n| 1 |  | x |');
  });

  it('keeps the indent of a table in a list item', () => {
    const table = '  | A   |\n  | --- |\n  | 1   |';
    expect(write(table, 1, 0, 'four').after).toBe('  | A    |\n  | ---- |\n  | four |');
  });
});

describe('pipeTable', () => {
  it('reads no table from lines without a delimiter row', () => {
    const doc = '<table>\n<tr><td>1</td></tr>\n</table>';
    expect(pipeTable(EditorState.create({ doc }), { from: 0, to: doc.length })).toBeUndefined();
  });
});

describe('cellRange', () => {
  it('finds a cell without the spaces around it, and no cell past a short row', () => {
    const doc = '| A | B |\n|-|-|\n|  one |';
    const table = pipeTable(EditorState.create({ doc }), { from: 0, to: doc.length });
    const at = table && cellRange(table, { row: 1, column: 0 });
    expect(doc.slice(at?.from, at?.to)).toBe('one');
    expect(table && cellRange(table, { row: 1, column: 1 })).toBeUndefined();
  });
});

describe('escapePipes', () => {
  it('escapes pipes at the text edges too', () => {
    expect(['|', '|a|', 'a||b', ''].map(escapePipes)).toEqual(['\\|', '\\|a\\|', 'a\\|\\|b', '']);
  });
});
