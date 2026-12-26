// Edits a table's cells in place in Live Preview (PRD LIVE-13, docs/SDD.md section 12.47). The editor's selection says
// which cell is being edited: while it is inside a drawn table and the editor has the focus, a box opens in that cell,
// whether a click, an arrow key, undo or a command put it there. Each keystroke in the box is written to the note at
// once, so saving, undo and the kept session see it as they see any typing, and the box holds nothing of its own.
import { type ChangeSpec, type Extension, Prec } from '@codemirror/state';
import { EditorView, keymap, runScopeHandlers, ViewPlugin, type ViewUpdate } from '@codemirror/view';
import { joinLines, makeBox, selectionIn } from './cellBox';
import { selectedTable, showTableSource } from './previewState';
import { beside, cellRange, pipeTable, type TextRange, writeCell } from './tableCells';
import { type CellPlace, type Table, tableCommand } from './tables';
import { cellElement, followText, placeOf, showCell } from './tableWidget';
import { enterTable } from './tablePress';

/** The box open in a cell. */
interface OpenBox {
  readonly input: HTMLTextAreaElement;
  readonly cell: HTMLTableCellElement;

  /** The cell's text when the box opened, which Escape puts back. */
  readonly original: string;

  /** The cell's text in the note, as the box last read or wrote it. */
  readonly written: string;
}

/** The editor's keys that work in a box, with Ctrl: formatting, undo and Find. The rest are the box's own. */
const editorKeys: ReadonlySet<string> = new Set(['b', 'i', '`', 'k', 'z', 'y', 'f', 'g', '/']);

/** The class the editor's scroller has while a box is open, so the selection behind the table is not drawn. */
const openClass = 'cm-cell-open';

/** Keeps a box open in the cell the selection is in. */
class CellEditor {
  private box: OpenBox | undefined;
  private scheduled = false;
  private destroyed = false;

  /**
   * Creates the editor's cell editing.
   * @param view The editor.
   */
  constructor(private readonly view: EditorView) {
    this.schedule();
  }

  /**
   * Follows the selection once an update is over, when it may have moved into, within or out of a table.
   * @param update The update.
   */
  update(update: ViewUpdate): void {
    if (this.box !== undefined || selectedTable(update.state) !== undefined) {
      this.schedule();
    }
  }

  /** Leaves the box to the view that is going away. */
  destroy(): void {
    this.destroyed = true;
    this.box = undefined;
    this.view.scrollDOM.classList.remove(openClass);
  }

  /**
   * Reads the table the selection is in.
   * @returns The table, or `undefined` when it is in none.
   */
  private table(): Table | undefined {
    const range = selectedTable(this.view.state);
    return range && pipeTable(this.view.state, range);
  }

  /** Follows the selection after the current update, before the next key arrives. */
  private schedule(): void {
    if (!this.scheduled) {
      this.scheduled = true;
      queueMicrotask(() => {
        this.scheduled = false;
        this.follow();
      });
    }
  }

  /** Opens, moves or closes the box, so it is in the cell the selection is in. */
  private follow(): void {
    if (this.destroyed) {
      return;
    }

    const table = selectedTable(this.view.state);
    const focused = this.view.root.activeElement;
    const active = focused === this.view.contentDOM || (this.box !== undefined && focused === this.box.input);
    if (this.box !== undefined && (table === undefined || !this.isAt(this.box, table))) {
      this.close();
      if (active && table === undefined) {
        this.view.focus();
      }
    }

    if (table !== undefined && this.box !== undefined) {
      this.refresh(this.box, table);
    } else if (table !== undefined && active) {
      this.open(table);
    }
  }

  /**
   * Tells whether a box is in the cell the selection is in.
   * @param box The box.
   * @param range The table the selection is in.
   * @returns Whether it is.
   */
  private isAt(box: OpenBox, range: TextRange): boolean {
    const element = box.cell.closest('.cm-lp-table');
    const cursor = pipeTable(this.view.state, range, this.view.state.selection.main.head)?.cursor;
    if (!box.input.isConnected || element === null || this.view.posAtDOM(element) !== range.from) {
      return false;
    }

    const place = placeOf(box.cell);
    return place.row === cursor?.row && place.column === cursor.column;
  }

  /**
   * Opens a box in the cell the selection is in, with the part of its text that is selected. A table that no longer
   * reads as one shows its source instead, so the cursor is never somewhere unseen.
   * @param range The table.
   */
  private open(range: TextRange): void {
    const { state } = this.view;
    const table = pipeTable(state, range, state.selection.main.head);
    const element = tableElement(this.view, range);
    if (element === undefined) {
      return;
    }

    if (table !== undefined) {
      followText(element, table.rows);
    }

    const cell = table && cellElement(element, table.cursor);
    const at = table && cellRange(table, table.cursor);
    if (cell === undefined || at === undefined) {
      this.view.dispatch({ effects: showTableSource.of(range.from) });
      return;
    }

    const input = makeBox(state.sliceDoc(at.from, at.to));
    const box: OpenBox = { input, cell, original: input.value, written: input.value };
    this.box = box;
    cell.replaceChildren(input);
    this.view.scrollDOM.classList.add(openClass);
    input.addEventListener('input', () => this.write());
    input.addEventListener('keydown', (event) => this.onKey(event));
    input.addEventListener('selectionchange', () => this.report());
    input.addEventListener('blur', () => this.onBlur(input));
    input.focus({ preventScroll: true });
    this.select(input, at);
    this.view.requestMeasure();
  }

  /** Closes the box and shows the cell as text. The selection stays where it is. */
  private close(): void {
    const box = this.box;
    if (box === undefined) {
      return;
    }

    // Taken first, since taking the box out of the page tells it that it lost the focus.
    this.box = undefined;
    this.view.scrollDOM.classList.remove(openClass);
    showCell(box.cell, box.written);
    this.view.requestMeasure();
  }

  /**
   * Closes the box when the focus goes elsewhere on the page. When the whole window loses it, the box stays, so the
   * user comes back to it.
   * @param input The box.
   */
  private onBlur(input: HTMLTextAreaElement): void {
    if (this.box?.input === input && this.view.root.activeElement !== input) {
      this.close();
    }
  }

  /**
   * Shows the cell's text again when something other than the box changed it, such as undo or a formatting command.
   * @param box The box.
   * @param range The table.
   */
  private refresh(box: OpenBox, range: TextRange): void {
    const { state } = this.view;
    const table = pipeTable(state, range, state.selection.main.head);
    const at = table && cellRange(table, table.cursor);
    const text = at && state.sliceDoc(at.from, at.to);
    if (at !== undefined && text !== undefined && text !== box.written) {
      box.input.value = text;
      this.box = { ...box, written: text };
      this.select(box.input, at);
    }
  }

  /**
   * Selects in the box what is selected in the cell's text.
   * @param input The box, holding the cell's text.
   * @param at Where that text is.
   */
  private select(input: HTMLTextAreaElement, at: TextRange): void {
    const { from, to, head } = this.view.state.selection.main;
    const within = (position: number): number => Math.min(Math.max(position, at.from), at.to) - at.from;
    input.setSelectionRange(within(from), within(to), head === from && from !== to ? 'backward' : 'forward');
  }

  /** Writes the box's text to the note. */
  private write(): void {
    const box = this.box;
    const range = selectedTable(this.view.state);
    if (box === undefined || range === undefined) {
      return;
    }

    joinLines(box.input);
    this.writeText(box, range, box.input.value);
  }

  /**
   * Writes a text to the box's cell, with the selection the box has.
   * @param box The box.
   * @param range The table.
   * @param text The text.
   */
  private writeText(box: OpenBox, range: TextRange, text: string): void {
    const { state } = this.view;
    const place = placeOf(box.cell);
    const table = pipeTable(state, range);
    const changes = state.changes(table === undefined ? [] : writeCell(table, place, text));
    const after = state.update({ changes }).state;
    const next = pipeTable(after, { from: range.from, to: changes.mapPos(range.to, 1) });
    const at = next && cellRange(next, place);
    if (changes.empty || at === undefined) {
      return;
    }

    const written = after.sliceDoc(at.from, at.to);
    this.box = { ...box, written };
    this.view.dispatch({ changes, selection: selectionIn(box.input, at, written), userEvent: 'input.type.cell' });
  }

  /** Moves the editor's selection to where the box's is, so commands and the status bar work on it. */
  private report(): void {
    const box = this.box;
    const table = this.table();
    const at = box && table && cellRange(table, placeOf(box.cell));
    if (box === undefined || at === undefined || this.view.root.activeElement !== box.input) {
      return;
    }

    const selection = selectionIn(box.input, at, box.written);
    if (!selection.eq(this.view.state.selection)) {
      this.view.dispatch({ selection });
    }
  }

  /**
   * Handles a key in the box: Tab, Enter and the arrow keys at the text's edges move between cells, Escape puts the
   * cell's text back, and the editor's own shortcuts that suit a cell go to the editor.
   * @param event The key.
   */
  private onKey(event: KeyboardEvent): void {
    const box = this.box;
    if (box === undefined || event.isComposing) {
      return;
    }

    const command = event.ctrlKey || event.metaKey;
    const handled = command || event.altKey
      ? this.runEditorKey(event, command)
      : event.key === 'F3'
        ? runScopeHandlers(this.view, event, 'editor')
        : this.moveBy(event, box);
    if (handled) {
      event.preventDefault();
      event.stopPropagation();
    }
  }

  /**
   * Runs one of the editor's shortcuts on the cell.
   * @param event The key.
   * @param command Whether Ctrl is down.
   * @returns Whether it ran.
   */
  private runEditorKey(event: KeyboardEvent, command: boolean): boolean {
    if (!command || !editorKeys.has(event.key.toLowerCase())) {
      return false;
    }

    this.report();
    runScopeHandlers(this.view, event, 'editor');
    return true;
  }

  /**
   * Moves to another cell, or out of the table, when a key asks for it.
   * @param event The key.
   * @param box The box.
   * @returns Whether it did.
   */
  private moveBy(event: KeyboardEvent, box: OpenBox): boolean {
    const { row, column } = placeOf(box.cell);
    const { selectionStart, selectionEnd, value } = box.input;
    const atStart = selectionEnd === 0;
    const atEnd = selectionStart === value.length;
    const oneLine = box.input.clientHeight < 2 * Number.parseFloat(getComputedStyle(box.input).lineHeight);
    switch (event.key) {
      case 'Tab':
        return this.step(event.shiftKey ? 'previousCell' : 'nextCell');
      case 'Enter':
        return this.goTo({ row: row + 1, column }, 'all') || this.leave(1, true);
      case 'Escape':
        this.restore(box);
        return this.leave(1, false) || this.leave(-1, false) || true;
      case 'ArrowUp':
        return !event.shiftKey && (oneLine || atStart) && (this.goTo({ row: row - 1, column }, 'end') || this.leave(-1, false));
      case 'ArrowDown':
        return !event.shiftKey && (oneLine || atEnd) && (this.goTo({ row: row + 1, column }, 'end') || this.leave(1, false));
      case 'ArrowLeft':
        return !event.shiftKey && atStart && this.goBeside(-1);
      case 'ArrowRight':
        return !event.shiftKey && atEnd && this.goBeside(1);
      default:
        return false;
    }
  }

  /**
   * Puts back the text a cell had when its box opened.
   * @param box The box.
   */
  private restore(box: OpenBox): void {
    const range = selectedTable(this.view.state);
    if (range !== undefined && box.written !== box.original) {
      box.input.value = box.original;
      this.writeText(box, range, box.original);
    }
  }

  /**
   * Moves to the next or the previous cell in reading order, past a row's end. The table's own command does it where
   * it has a cell to add: after the last one, and in a row too short to have the next.
   * @param command Which way.
   * @returns Always, since Tab never leaves the table.
   */
  private step(command: 'nextCell' | 'previousCell'): boolean {
    const box = this.box;
    const table = this.table();
    if (box === undefined || table === undefined) {
      return true;
    }

    const target = beside(table, placeOf(box.cell), command === 'nextCell' ? 1 : -1);
    if (target.row < 0 || this.goTo(target, 'all')) {
      return true;
    }

    const spec = tableCommand(this.view.state, command);
    if (spec !== null) {
      this.view.dispatch(this.view.state.update(spec, { userEvent: 'input.table' }));
      this.followInView();
    }

    return true;
  }

  /**
   * Moves to the cell before or after this one, or out of the table past the first or the last.
   * @param step -1 for the one before, 1 for the one after.
   * @returns Whether there was somewhere to go.
   */
  private goBeside(step: -1 | 1): boolean {
    const box = this.box;
    const table = this.table();
    if (box === undefined || table === undefined) {
      return false;
    }

    const target = beside(table, placeOf(box.cell), step);
    return this.goTo(target, step > 0 ? 'start' : 'end') || this.leave(step, false);
  }

  /**
   * Moves to a cell.
   * @param place The cell.
   * @param select What to select of its text.
   * @returns Whether the table writes that cell.
   */
  private goTo(place: CellPlace, select: 'all' | 'start' | 'end'): boolean {
    const table = this.table();
    const at = place.row < 0 ? undefined : table && cellRange(table, place);
    if (at === undefined) {
      return false;
    }

    const head = select === 'start' ? at.from : at.to;
    this.dispatch(undefined, { anchor: select === 'all' ? at.from : head, head });
    return true;
  }

  /**
   * Moves the cursor out of the table, to the line beside it.
   * @param step -1 for the line above, 1 for the line below.
   * @param make Whether to add a line below a table that ends the note.
   * @returns Whether there was a line to go to.
   */
  private leave(step: -1 | 1, make: boolean): boolean {
    const { doc } = this.view.state;
    const range = selectedTable(this.view.state);
    if (range === undefined) {
      return false;
    }

    if (step < 0 ? range.from > 0 : range.to < doc.length) {
      this.dispatch(undefined, { anchor: step < 0 ? range.from - 1 : range.to + 1 });
      return true;
    }

    if (make) {
      this.dispatch({ from: range.to, insert: '\n' }, { anchor: range.to + 1 });
    }

    return make;
  }

  /**
   * Changes the note or moves the selection, follows it at once, and keeps where it went in view.
   * @param changes The changes, if any.
   * @param selection The selection.
   */
  private dispatch(
    changes: ChangeSpec | undefined,
    selection: { anchor: number; head?: number },
  ): void {
    this.view.dispatch({
      ...(changes === undefined ? {} : { changes, userEvent: 'input.table' }),
      selection,
    });
    this.followInView();
  }

  /** Follows the selection at once, and scrolls to the box, or to the cursor when it left the table. */
  private followInView(): void {
    this.follow();
    if (this.box === undefined) {
      this.view.dispatch({ effects: EditorView.scrollIntoView(this.view.state.selection.main.head) });
    } else {
      this.box.input.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
  }
}

/**
 * Finds a drawn table's element on the page.
 * @param view The editor.
 * @param range The table.
 * @returns The element, or `undefined` when the table is scrolled too far away to be drawn.
 */
function tableElement(view: EditorView, range: TextRange): Element | undefined {
  return [...view.contentDOM.querySelectorAll('.cm-lp-table')].find((element) => view.posAtDOM(element) === range.from);
}

/**
 * Gets in-place editing of the cells of the tables Live Preview draws, and the arrow keys' way into them.
 * @returns The extension.
 */
export function editCells(): Extension {
  const arrows = keymap.of([
    { key: 'ArrowUp', run: (view) => enterTable(view, -1, false) },
    { key: 'ArrowDown', run: (view) => enterTable(view, 1, false) },
    { key: 'ArrowLeft', run: (view) => enterTable(view, -1, true) },
    { key: 'ArrowRight', run: (view) => enterTable(view, 1, true) },
  ]);
  return [ViewPlugin.fromClass(CellEditor), Prec.high(arrows)];
}
