// The text side of editing a table's cells in place in Live Preview (PRD LIVE-13): where a cell is written, and the
// change that writes it. A cell's place is read from the note's own text each time, never remembered from the drawn
// table, so an edit cannot go where the text no longer is. Plain functions over CodeMirror's state, so they test
// without a browser.
import type { EditorState } from '@codemirror/state';
import { alignedLines, cellBounds, type CellPlace, indentOf, readTable, type Table } from './tables';

/** A range of the note's text. */
export interface TextRange {
  readonly from: number;
  readonly to: number;
}

/** One replacement in the note's text. */
export interface TextChange extends TextRange {
  readonly insert: string;
}

/**
 * Reads the pipe table a range of whole lines holds.
 * @param state The editor state.
 * @param range The range.
 * @param head Where the cursor is; the table's start when it does not matter.
 * @returns The table, or `undefined` when the lines are not a pipe table, as raw HTML's are not.
 */
export function pipeTable(state: EditorState, range: TextRange, head = range.from): Table | undefined {
  return readTable(state, state.doc.lineAt(range.from).number, state.doc.lineAt(range.to).number, head);
}

/**
 * Gets the line a row is written on: the delimiter row comes after the header.
 * @param row The row, the header being 0.
 * @returns The line's index in the table.
 */
function lineOf(row: number): number {
  return row === 0 ? 0 : row + 1;
}

/**
 * Finds a cell's text, without the spaces around it.
 * @param table The table.
 * @param place The cell.
 * @returns The range, empty for an empty cell, or `undefined` when a short row does not write the cell.
 */
export function cellRange(table: Table, place: CellPlace): TextRange | undefined {
  const line = table.lines[lineOf(place.row)];
  const bounds = line === undefined ? undefined : cellBounds(line.text)[place.column];
  if (line === undefined || bounds === undefined) {
    return undefined;
  }

  const [from, to] = bounds;
  const written = line.text.slice(from, to);
  const start = written.trim() === '' ? Math.min(1, written.length) : written.length - written.trimStart().length;
  return { from: line.from + from + start, to: line.from + from + start + written.trim().length };
}

/**
 * Escapes the pipes in a cell's text that would end the cell; one already escaped, or in a code span, stays.
 * @param text The text.
 * @returns The text to write.
 */
export function escapePipes(text: string): string {
  // The pipes either side make the text a row of its own, so a pipe at its start or end counts as one inside it.
  return cellBounds(`|${text}|`)
    .map(([from, to]) => `|${text}|`.slice(from, to))
    .join('\\|');
}

/**
 * Tells whether a line reads back as the cells it was written from.
 * @param text The line.
 * @param cells The cells, padded to the table's width.
 * @returns Whether it does.
 */
function readsAs(text: string, cells: readonly string[]): boolean {
  const read = cellBounds(text).map(([from, to]) => text.slice(from, to).trim());
  return read.length <= cells.length && cells.every((cell, column) => (read[column] ?? '') === cell);
}

/**
 * Finds the smallest change between two versions of a line, so an edit touches only what differs (PRD LIVE-5).
 * @param line The line as it is.
 * @param text The line as it should be.
 * @returns The change, or none when they are the same.
 */
function lineChange(line: Table['lines'][number], text: string): TextChange[] {
  const old = line.text;
  if (old === text) {
    return [];
  }

  const shorter = Math.min(old.length, text.length);
  let start = 0;
  while (start < shorter && old[start] === text[start]) {
    start += 1;
  }

  let end = 0;
  while (end < shorter - start && old[old.length - 1 - end] === text[text.length - 1 - end]) {
    end += 1;
  }

  return [{ from: line.from + start, to: line.to - end, insert: text.slice(start, text.length - end) }];
}

/**
 * Writes a cell into its own line and leaves the rest of the line as it is.
 * @param table The table.
 * @param place The cell.
 * @param cells The row's cells with the new text in place.
 * @returns The line, which gets its outer pipes and every cell when the short way would not read back.
 */
function lineWith(table: Table, place: CellPlace, cells: readonly string[]): string {
  const line = table.lines[lineOf(place.row)];
  const range = cellRange(table, place);
  if (line !== undefined && range !== undefined) {
    const text =
      line.text.slice(0, range.from - line.from) + (cells[place.column] ?? '') + line.text.slice(range.to - line.from);
    if (readsAs(text, cells)) {
      return text;
    }
  }

  return `${indentOf(table)}| ${cells.join(' | ')} |`;
}

/**
 * Works out the change that writes a cell. A table whose pipes line up is kept lined up; in any other only the cell
 * changes. A pipe is escaped, and so are backticks when a code span left open would take in the cells after it.
 * @param table The table.
 * @param place The cell.
 * @param text The cell's new text, on one line.
 * @returns The changes, none when the text is already there.
 */
export function writeCell(table: Table, place: CellPlace, text: string): TextChange[] {
  const escaped = escapePipes(text.trim());
  const row = (table.rows[place.row] ?? []).with(place.column, escaped);
  const cell = readsAs(`| ${row.join(' | ')} |`, row) ? escaped : text.trim().replace(/(?<!\\)[`|]/g, '\\$&');
  const rows = table.rows.with(place.row, row.with(place.column, cell));
  const aligned = alignedLines(table, table.rows, table.alignments).every(
    (line, index) => line === table.lines[index]?.text,
  );
  if (aligned) {
    const lines = alignedLines(table, rows, table.alignments);
    return table.lines.flatMap((line, index) => lineChange(line, lines[index] ?? line.text));
  }

  const line = table.lines[lineOf(place.row)];
  return line === undefined ? [] : lineChange(line, lineWith(table, place, rows[place.row] ?? []));
}

/**
 * Finds the cell before or after another in reading order, past a row's end.
 * @param table The table.
 * @param place The cell.
 * @param step -1 for the one before, 1 for the one after.
 * @returns The cell's place, in row -1 before the first cell.
 */
export function beside(table: Table, place: CellPlace, step: -1 | 1): CellPlace {
  const columns = table.alignments.length;
  const index = place.row * columns + place.column + step;
  return { row: Math.floor(index / columns), column: (index + columns) % columns };
}
