// The ways into a drawn table in Live Preview: the mouse, the arrow keys from the lines around it, and the switch
// between a table's cells and its source (PRD LIVE-13). Each only moves the editor's selection; cellEditor.ts opens the
// box in the cell it lands in.
import { EditorSelection, type EditorState } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import { drawnTable, inTableSource, selectedTable, showTableSource } from './previewState';
import { cellRange, pipeTable, type TextRange } from './tableCells';
import type { CellPlace } from './tables';
import { cellBoxClass, placeOf, sourceButtonClass } from './tableWidget';

/**
 * Finds where in a cell's text a press landed: under the pointer when the cell shows its text as written, and
 * otherwise at its end, since hidden syntax would put it somewhere else.
 * @param event The press.
 * @param cell The cell.
 * @param text The cell's text.
 * @returns The offset in the text.
 */
function offsetAt(event: MouseEvent, cell: Element, text: string): number {
  const caret = document.caretPositionFromPoint(event.clientX, event.clientY);
  const only = cell.childNodes.length === 1 ? cell.firstChild : null;
  return caret !== null && caret.offsetNode === only && only.textContent === text ? caret.offset : text.length;
}

/**
 * Finds the text of a cell, or for one a short row does not write, of the last cell the row does.
 * @param state The editor state.
 * @param from Where the table starts.
 * @param place The cell.
 * @returns The text's range, or `undefined` when there is no such table or row.
 */
export function nearestCell(state: EditorState, from: number, place: CellPlace): TextRange | undefined {
  const range = drawnTable(state, { from, to: from });
  const table = range && pipeTable(state, range);
  if (table === undefined) {
    return undefined;
  }

  const columns = Array.from({ length: place.column + 1 }, (_, column) => place.column - column);
  return columns.map((column) => cellRange(table, { row: place.row, column })).find((at) => at !== undefined);
}

/**
 * Handles a press on a drawn table: on its button, shows its source; on a cell, puts the cursor in it. A press in the
 * box of the cell being edited leaves the cursor alone.
 * @param event The press.
 * @param target What was pressed.
 * @param view The editor.
 * @returns Whether the press was on a drawn table.
 */
export function pressTable(event: MouseEvent, target: Element, view: EditorView): boolean {
  const element = target.closest('.cm-lp-table');
  if (element === null || target.closest('.' + cellBoxClass) !== null) {
    return element !== null;
  }

  const from = view.posAtDOM(element);
  if (target.closest('.' + sourceButtonClass) !== null) {
    openSource(view, from);
    return true;
  }

  const cell = target.closest<HTMLTableCellElement>('th, td');
  const at = cell === null ? undefined : nearestCell(view.state, from, placeOf(cell));
  if (cell !== null && at !== undefined) {
    const offset = offsetAt(event, cell, view.state.sliceDoc(at.from, at.to));
    view.dispatch({ selection: { anchor: Math.min(at.from + offset, at.to) } });
  }

  return true;
}

/**
 * Finds the cell an arrow key goes into from the line above or below a drawn table, which the editor's own arrow keys
 * step over: the first cell going forward, and going back the last row's first cell, or its last with the left arrow.
 * @param state The editor state.
 * @param step -1 for up or left, 1 for down or right.
 * @param along Whether the key is left or right, which leaves a line only from its end.
 * @returns Where the cursor goes, or `undefined` when no table is there.
 */
export function cellBeside(state: EditorState, step: -1 | 1, along: boolean): number | undefined {
  const { empty, head } = state.selection.main;
  const line = state.doc.lineAt(head);
  const edge = step < 0 ? line.from : line.to;
  const beside = edge + step;
  if (!empty || (along && head !== edge) || beside < 0 || beside > state.doc.length) {
    return undefined;
  }

  const range = drawnTable(state, { from: beside, to: beside });
  const table = range && pipeTable(state, range);
  if (table === undefined || selectedTable(state) !== undefined) {
    return undefined;
  }

  const row = step < 0 ? table.rows.length - 1 : 0;
  const last = step < 0 && along;
  return last ? nearestCell(state, beside, { row, column: table.alignments.length - 1 })?.to : cellRange(table, { row, column: 0 })?.from;
}

/**
 * Moves the cursor from a line beside a drawn table into it.
 * @param view The editor.
 * @param step -1 for up or left, 1 for down or right.
 * @param along Whether the key is left or right.
 * @returns Whether it did; up and down inside a wrapped line are left to the editor.
 */
export function enterTable(view: EditorView, step: -1 | 1, along: boolean): boolean {
  const anchor = cellBeside(view.state, step, along);
  const { main } = view.state.selection;
  const line = view.state.doc.lineAt(main.head);
  const moved = along ? undefined : view.moveVertically(main, step > 0).head;
  const within = moved !== undefined && moved !== main.head && moved >= line.from && moved <= line.to;
  const edge = step < 0 ? line.from : line.to;
  if (anchor === undefined || (within && moved !== edge)) {
    return false;
  }

  view.dispatch({ selection: { anchor }, scrollIntoView: true });
  return true;
}

/**
 * Shows a table's source, with the cursor where it was when it was in the table.
 * @param view The editor.
 * @param from Where the table starts.
 */
function openSource(view: EditorView, from: number): void {
  const inside = selectedTable(view.state)?.from === from;
  const selection = inside ? view.state.selection : EditorSelection.single(from);
  view.dispatch({ selection, effects: showTableSource.of(from), scrollIntoView: true });
  view.focus();
}

/**
 * Shows the source of the table whose cell the cursor is in, or draws the table shown as its source again.
 * @param view The editor.
 * @returns Whether the cursor was in a table.
 */
export function toggleTableSource(view: EditorView): boolean {
  const table = selectedTable(view.state);
  if (table !== undefined) {
    openSource(view, table.from);
    return true;
  }

  if (!inTableSource(view.state)) {
    return false;
  }

  view.dispatch({ selection: view.state.selection, effects: showTableSource.of(undefined) });
  return true;
}
