// Table editing (PRD LIVE-8): Tab and Shift+Tab move between a pipe table's cells, and commands add and remove rows
// and columns, align a column and delete the table. Each edit realigns the table it changed, and only that table, so
// the cells line up in Source mode.
import type { EditorState, TransactionSpec } from '@codemirror/state';
import { syntaxTree } from '@codemirror/language';

/** The table commands: moving between cells, adding and removing rows and columns, aligning, and deleting. */
export type TableCommand =
  | 'nextCell'
  | 'previousCell'
  | 'addRowAbove'
  | 'addRow'
  | 'removeRow'
  | 'addColumnLeft'
  | 'addColumn'
  | 'removeColumn'
  | 'alignLeft'
  | 'alignCenter'
  | 'alignRight'
  | 'deleteTable';

/** A column's alignment, as its delimiter cell gives it. */
export type Alignment = 'none' | 'left' | 'center' | 'right';

/** The alignment each align command sets. */
const alignCommands: ReadonlyMap<TableCommand, Alignment> = new Map<TableCommand, Alignment>([
  ['alignLeft', 'left'],
  ['alignCenter', 'center'],
  ['alignRight', 'right'],
]);

/** A cell's place: its row, the header being 0, and its column. */
export interface CellPlace {
  readonly row: number;
  readonly column: number;
}

/** A table's text and contents, and the cell the cursor is in. */
export interface Table {
  /** The document positions of the table's lines, the delimiter row second. */
  readonly lines: readonly { readonly from: number; readonly to: number; readonly text: string }[];

  /** The cells' text, trimmed: the header row first, then the body rows; the delimiter row is not one of them. */
  readonly rows: string[][];

  /** Each column's alignment. */
  readonly alignments: Alignment[];

  /** The cell the cursor is in; the delimiter row counts as the header. */
  readonly cursor: CellPlace;
}

/** A delimiter row: cells of at least one dash, each with an optional colon either side. */
const delimiterRow = /^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$/;

/**
 * Finds the bounds of a row's cells: between its pipes, without the leading and trailing pipe. A pipe escaped with a
 * backslash, or inside a code span, does not end a cell, as Markdig reads it.
 * @param text The row's text.
 * @returns Each cell's start and end in the text, untrimmed.
 */
export function cellBounds(text: string): [number, number][] {
  const start = text.length - text.trimStart().length;
  let end = text.trimEnd().length;
  const from = text[start] === '|' ? start + 1 : start;
  if (end > from && text[end - 1] === '|' && text[end - 2] !== '\\') {
    end -= 1;
  }

  const bounds: [number, number][] = [];
  let cell = from;
  for (const pipe of pipesBetween(text, from, end, true) ?? pipesBetween(text, from, end, false) ?? []) {
    bounds.push([cell, pipe]);
    cell = pipe + 1;
  }

  bounds.push([cell, end]);
  return bounds;
}

/**
 * Finds the pipes that separate cells.
 * @param text The row's text.
 * @param from Where the cells start.
 * @param to Where the cells end.
 * @param spans Whether backticks open code spans.
 * @returns The pipes' offsets, or `undefined` when a code span is left open, so its backticks are plain text.
 */
function pipesBetween(text: string, from: number, to: number, spans: boolean): number[] | undefined {
  const pipes: number[] = [];
  let fence = 0;
  for (let index = from; index < to; index += 1) {
    if (text[index] === '\\') {
      index += 1;
    } else if (spans && text[index] === '`') {
      const run = /^`+/.exec(text.slice(index))?.[0].length ?? 1;
      fence = fence === 0 ? run : fence === run ? 0 : fence;
      index += run - 1;
    } else if (text[index] === '|' && fence === 0) {
      pipes.push(index);
    }
  }

  return fence === 0 ? pipes : undefined;
}

/**
 * Reads a delimiter cell's alignment.
 * @param cell The cell's text, trimmed.
 * @returns The alignment.
 */
function alignmentOf(cell: string): Alignment {
  const left = cell.startsWith(':');
  const right = cell.endsWith(':');
  return left && right ? 'center' : left ? 'left' : right ? 'right' : 'none';
}

/**
 * Tells whether a position is inside fenced or indented code, where pipes are only text.
 * @param state The editor state.
 * @param position The position.
 * @returns Whether it is.
 */
function inCode(state: EditorState, position: number): boolean {
  for (let node = syntaxTree(state).resolveInner(position); node.parent !== null; node = node.parent) {
    if (node.name === 'FencedCode' || node.name === 'CodeBlock') {
      return true;
    }
  }

  return false;
}

/**
 * Finds the table the cursor is in: the run of lines holding pipes around it, from the line above its first
 * delimiter row.
 * @param state The editor state.
 * @returns The table, or `undefined` when the cursor is not in one.
 */
function findTable(state: EditorState): Table | undefined {
  const head = state.selection.main.head;
  const doc = state.doc;
  const here = doc.lineAt(head);
  if (!here.text.includes('|') || inCode(state, head)) {
    return undefined;
  }

  let first = here.number;
  let last = here.number;
  while (first > 1 && doc.line(first - 1).text.includes('|')) {
    first -= 1;
  }

  while (last < doc.lines && doc.line(last + 1).text.includes('|')) {
    last += 1;
  }

  let header = first;
  while (header < last && !delimiterRow.test(doc.line(header + 1).text)) {
    header += 1;
  }

  if (header >= last || here.number < header) {
    return undefined;
  }

  return readTable(state, header, last, head);
}

/**
 * Reads a table from its lines.
 * @param state The editor state.
 * @param first The header row's line number.
 * @param last The last row's line number.
 * @param head Where the cursor is, on one of the lines.
 * @returns The table, or `undefined` when the second line is not a delimiter row.
 */
export function readTable(state: EditorState, first: number, last: number, head: number): Table | undefined {
  const doc = state.doc;
  if (last <= first || !delimiterRow.test(doc.line(first + 1).text)) {
    return undefined;
  }

  const lines = [];
  for (let number = first; number <= last; number += 1) {
    const line = doc.line(number);
    lines.push({ from: line.from, to: line.to, text: line.text });
  }

  const here = doc.lineAt(head);
  const cells = lines.map((line) => cellBounds(line.text).map(([from, to]) => line.text.slice(from, to).trim()));
  const [names = [], delimiters = [], ...body] = cells;
  const width = Math.max(...cells.map((row) => row.length));
  const lineIndex = here.number - first;
  const column = cellBounds(here.text).findIndex(([, to]) => head - here.from <= to);
  return {
    lines,
    rows: [names, ...body].map((row) => [...row, ...Array<string>(width - row.length).fill('')]),
    alignments: [...delimiters.map(alignmentOf), ...Array<Alignment>(width - delimiters.length).fill('none')],
    cursor: { row: Math.max(0, lineIndex - 1), column: column < 0 ? width - 1 : column },
  };
}

/**
 * Writes a delimiter cell.
 * @param alignment The column's alignment.
 * @param width The column's width.
 * @returns The cell.
 */
function delimiterCell(alignment: Alignment, width: number): string {
  const left = alignment === 'left' || alignment === 'center' ? ':' : '';
  const right = alignment === 'right' || alignment === 'center' ? ':' : '';
  return left + '-'.repeat(width - left.length - right.length) + right;
}

/**
 * Gets the width each column takes when the table is aligned.
 * @param rows The cells.
 * @param columns How many columns there are.
 * @returns The widths.
 */
function columnWidths(rows: readonly (readonly string[])[], columns: number): number[] {
  return Array.from({ length: columns }, (_, column) =>
    Math.max(3, ...rows.map((row) => (row[column] ?? '').length)),
  );
}

/**
 * Writes a table's lines aligned, each with the indent its header has, so a table inside a list item stays in it.
 * @param table The table as it is in the document.
 * @param rows The cells to write.
 * @param alignments The columns' alignments.
 * @returns The lines, the delimiter row second.
 */
export function alignedLines(
  table: Table,
  rows: readonly (readonly string[])[],
  alignments: readonly Alignment[],
): string[] {
  const widths = columnWidths(rows, alignments.length);
  const indent = indentOf(table);
  const line = (cells: readonly string[]): string =>
    `${indent}| ${cells.map((cell, column) => cell.padEnd(widths[column] ?? 3)).join(' | ')} |`;
  const [header = [], ...body] = rows;
  const delimiters = alignments.map((alignment, column) => delimiterCell(alignment, widths[column] ?? 3));
  return [line(header), line(delimiters), ...body.map(line)];
}

/**
 * Gets the spaces before a table's header row.
 * @param table The table.
 * @returns The indent.
 */
export function indentOf(table: Table): string {
  return /^\s*/.exec(table.lines[0]?.text ?? '')?.[0] ?? '';
}

/**
 * Writes a table aligned, and selects a cell's text. Only the lines whose text changes are replaced.
 * @param table The table as it is in the document.
 * @param rows The cells to write.
 * @param alignments The columns' alignments.
 * @param target The cell to select.
 * @returns The transaction.
 */
function rewrite(table: Table, rows: string[][], alignments: Alignment[], target: CellPlace): TransactionSpec {
  const widths = columnWidths(rows, alignments.length);
  const text = alignedLines(table, rows, alignments);
  const changes: { from: number; to?: number; insert?: string }[] = [];
  table.lines.forEach((old, index) => {
    const next = text[index];
    if (next !== undefined && next !== old.text) {
      changes.push({ from: old.from, to: old.to, insert: next });
    }
  });

  const kept = Math.min(text.length, table.lines.length);
  const start = table.lines[0]?.from ?? 0;
  const end = table.lines.at(-1)?.to ?? start;
  if (text.length > kept) {
    changes.push({ from: end, insert: `\n${text.slice(kept).join('\n')}` });
  } else if (table.lines.length > kept) {
    changes.push({ from: table.lines[kept - 1]?.to ?? end, to: end });
  }

  const lineIndex = target.row === 0 ? 0 : target.row + 1;
  const lineStart = start + text.slice(0, lineIndex).reduce((sum, row) => sum + row.length + 1, 0);
  const anchor = lineStart + indentOf(table).length + 2 + widths.slice(0, target.column).reduce((sum, width) => sum + width + 3, 0);
  return {
    changes,
    selection: { anchor, head: anchor + (rows[target.row]?.[target.column] ?? '').length },
    scrollIntoView: true,
  };
}

/**
 * Works out a command's cells and the cell to select afterwards.
 * @param table The table.
 * @param command The command.
 * @returns The rows, the alignments and the target cell, or `undefined` when the command does not apply here.
 */
function apply(
  table: Table,
  command: TableCommand,
): { rows: string[][]; alignments: Alignment[]; target: CellPlace } | undefined {
  const { rows, alignments } = table;
  const { row, column } = table.cursor;
  const columns = alignments.length;
  const empty = (): string[] => Array<string>(columns).fill('');
  switch (command) {
    case 'nextCell': {
      const last = column + 1 >= columns && row + 1 >= rows.length;
      const target = column + 1 < columns ? { row, column: column + 1 } : { row: row + 1, column: 0 };
      return { rows: last ? [...rows, empty()] : rows, alignments, target };
    }
    case 'previousCell': {
      const back = row > 0 ? { row: row - 1, column: columns - 1 } : { row, column };
      return { rows, alignments, target: column > 0 ? { row, column: column - 1 } : back };
    }
    case 'addRowAbove':
      return row === 0 ? undefined : { rows: rows.toSpliced(row, 0, empty()), alignments, target: { row, column } };
    case 'addRow':
      return { rows: rows.toSpliced(row + 1, 0, empty()), alignments, target: { row: row + 1, column } };
    case 'removeRow':
      return row === 0
        ? undefined
        : { rows: rows.toSpliced(row, 1), alignments, target: { row: Math.min(row, rows.length - 2), column } };
    case 'addColumnLeft':
      return {
        rows: rows.map((cells) => cells.toSpliced(column, 0, '')),
        alignments: alignments.toSpliced(column, 0, 'none'),
        target: { row, column },
      };
    case 'addColumn':
      return {
        rows: rows.map((cells) => cells.toSpliced(column + 1, 0, '')),
        alignments: alignments.toSpliced(column + 1, 0, 'none'),
        target: { row, column: column + 1 },
      };
    case 'removeColumn':
      return columns === 1
        ? undefined
        : {
            rows: rows.map((cells) => cells.toSpliced(column, 1)),
            alignments: alignments.toSpliced(column, 1),
            target: { row, column: Math.min(column, columns - 2) },
          };
    default: {
      const alignment = alignCommands.get(command);
      return alignment === undefined
        ? undefined
        : { rows, alignments: align(alignments, column, alignment), target: { row, column } };
    }
  }
}

/**
 * Sets a column's alignment, or takes it off when the column already has it, as the formatting commands do.
 * @param alignments The columns' alignments.
 * @param column The column.
 * @param alignment The alignment.
 * @returns The alignments after.
 */
function align(alignments: Alignment[], column: number, alignment: Alignment): Alignment[] {
  return alignments.with(column, alignments[column] === alignment ? 'none' : alignment);
}

/**
 * Deletes a table's lines, with one blank line of those around it when it stood between two, and puts the cursor
 * where it was.
 * @param state The editor state.
 * @param table The table.
 * @returns The transaction.
 */
function deleteTable(state: EditorState, table: Table): TransactionSpec {
  const doc = state.doc;
  const from = table.lines[0]?.from ?? 0;
  const end = table.lines.at(-1)?.to ?? from;
  const first = doc.lineAt(from);
  const blankAbove = first.number === 1 || doc.line(first.number - 1).text.trim() === '';
  const below = doc.lineAt(end).number < doc.lines ? doc.line(doc.lineAt(end).number + 1) : undefined;
  const blankBelow = below !== undefined && below.text.trim() === '';
  let to = below === undefined ? end : below.from;
  if (blankAbove && blankBelow) {
    to = below.number < doc.lines ? below.to + 1 : below.to;
  }

  const start = below === undefined && from > 0 ? from - 1 : from;
  return { changes: { from: start, to }, selection: { anchor: start }, scrollIntoView: true };
}

/**
 * Tells whether the cursor is in a table, so the right-click menu offers the table commands.
 * @param state The editor state.
 * @returns Whether it is.
 */
export function inTable(state: EditorState): boolean {
  return findTable(state) !== undefined;
}

/**
 * Works out a table command's change.
 * @param state The editor state.
 * @param command The command.
 * @returns The transaction, or `null` when the cursor is not in a table or the command does not apply there.
 */
export function tableCommand(state: EditorState, command: TableCommand): TransactionSpec | null {
  const table = findTable(state);
  if (table !== undefined && command === 'deleteTable') {
    return deleteTable(state, table);
  }

  const result = table === undefined ? undefined : apply(table, command);
  return table === undefined || result === undefined
    ? null
    : rewrite(table, result.rows, result.alignments, result.target);
}
