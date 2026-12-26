// The widget that draws a pipe table in Live Preview, with the </> button that shows its source (PRD LIVE-13). A new
// map changes only the cells that differ, so the cell being edited, whose box cellEditor.ts puts in the table, keeps
// its box, its cursor and the focus while the rest is drawn again around it.
import { WidgetType } from '@codemirror/view';
import type { PreviewHost } from './previewWidgets';
import { cellBounds, type CellPlace } from './tables';

/** The class of the box that edits a cell. */
export const cellBoxClass = 'markpad-cell-editor';

/** The class of the button that shows a table's source. */
export const sourceButtonClass = 'markpad-table-source';

/** A cell as the newest map draws it: its HTML, and the text it was drawn from. */
interface CellDrawing {
  readonly cell: HTMLTableCellElement;
  readonly text: string;
}

/** What the newest map draws in each cell on the page. */
const drawings = new WeakMap<HTMLTableCellElement, CellDrawing>();

/** The cells that show their text as written, because it changed since the newest map. */
const plain = new WeakSet<HTMLTableCellElement>();

/** What draws the math and code in each table's cells. */
const hosts = new WeakMap<Element, PreviewHost>();

/**
 * Reads the cells' text from a table's source, the delimiter row left out.
 * @param source The table's text.
 * @returns The rows.
 */
function rowsOf(source: string): string[][] {
  return source
    .split('\n')
    .filter((_, index) => index !== 1)
    .map((line) => cellBounds(line).map(([from, to]) => line.slice(from, to).trim()));
}

/**
 * Lists a table's rows on the page.
 * @param element The table, or an element holding it.
 * @returns The rows, the header first.
 */
function rowElements(element: ParentNode): HTMLTableRowElement[] {
  return [...element.querySelectorAll('tr')];
}

/**
 * Finds a cell on the page.
 * @param element The widget's element.
 * @param place The cell.
 * @returns The cell, or `undefined` when the table drawn does not have it.
 */
export function cellElement(element: Element, place: CellPlace): HTMLTableCellElement | undefined {
  return rowElements(element)[place.row]?.cells[place.column];
}

/**
 * Finds where a cell is in its table.
 * @param cell The cell.
 * @returns Its place.
 */
export function placeOf(cell: HTMLTableCellElement): CellPlace {
  const table = cell.closest('table');
  const row = table === null ? 0 : rowElements(table).findIndex((candidate) => candidate.contains(cell));
  return { row, column: cell.cellIndex };
}

/**
 * Gives a drawn table a number of rows and columns, adding empty ones and removing the last ones.
 * @param table The table.
 * @param rows How many rows, the header included.
 * @param columns How many columns.
 */
function reshape(table: HTMLTableElement, rows: number, columns: number): void {
  const body = table.tBodies[0] ?? table.createTBody();
  let elements = rowElements(table);
  for (const extra of elements.slice(rows)) {
    extra.remove();
  }

  for (let count = elements.length; count < rows; count += 1) {
    body.append(document.createElement('tr'));
  }

  elements = rowElements(table);
  elements.forEach((row, index) => {
    for (const extra of [...row.cells].slice(columns)) {
      extra.remove();
    }

    while (row.cells.length < columns) {
      row.append(document.createElement(index === 0 ? 'th' : 'td'));
    }
  });
}

/**
 * Tells whether a cell holds the box that edits it.
 * @param cell The cell.
 * @returns Whether it does.
 */
function isEdited(cell: HTMLTableCellElement): boolean {
  return cell.querySelector('.' + cellBoxClass) !== null;
}

/**
 * Draws a cell from what the map gave for it.
 * @param cell The cell on the page.
 * @param drawing What it was drawn from.
 */
function drawCell(cell: HTMLTableCellElement, drawing: CellDrawing): void {
  plain.delete(cell);
  cell.innerHTML = drawing.cell.innerHTML;
  const widget = cell.closest('.cm-lp-table');
  if (widget !== null) {
    hosts.get(widget)?.draw(cell);
  }
}

/**
 * Shows a cell as text once its box closes: as the map drew it when the map had this text, and otherwise the text as
 * written, until the next map draws it.
 * @param cell The cell.
 * @param text The cell's text in the note.
 */
export function showCell(cell: HTMLTableCellElement, text: string): void {
  const drawing = drawings.get(cell);
  if (drawing !== undefined && drawing.text === text) {
    drawCell(cell, drawing);
    return;
  }

  plain.add(cell);
  cell.textContent = text;
}

/**
 * Gives a drawn table the rows and columns its text has now, showing the text of the cells that changed, so a row
 * just added can be typed in before the next map draws it.
 * @param element The widget's element.
 * @param rows The cells' text now, every row as wide as the table.
 */
export function followText(element: Element, rows: readonly (readonly string[])[]): void {
  const table = element.querySelector('table');
  const columns = rows[0]?.length ?? 0;
  const drawn = rowElements(element);
  if (table === null || (drawn.length === rows.length && drawn.every((row) => row.cells.length === columns))) {
    return;
  }

  reshape(table, rows.length, columns);
  rowElements(table).forEach((row, index) => {
    [...row.cells]
      .filter((cell, column) => !isEdited(cell) && (plain.has(cell) || drawings.get(cell)?.text !== rows[index]?.[column]))
      .forEach((cell) => showCell(cell, rows[index]?.[cell.cellIndex] ?? ''));
  });
}

/** Draws a pipe table. */
export class TableWidget extends WidgetType {
  /**
   * Creates the widget.
   * @param html The table's sanitized HTML.
   * @param source The table's text.
   * @param host Draws what the HTML only describes.
   */
  constructor(
    readonly html: string,
    readonly source: string,
    private readonly host: PreviewHost,
  ) {
    super();
  }

  /**
   * Tells whether another widget draws the same table from the same text.
   * @param other The other widget.
   * @returns Whether they match.
   */
  override eq(other: TableWidget): boolean {
    return other.html === this.html && other.source === this.source;
  }

  /**
   * Builds the table, with the rendered view's look, and its button.
   * @returns The element.
   */
  override toDOM(): HTMLElement {
    const element = document.createElement('div');
    element.className = 'cm-lp-widget cm-lp-block cm-lp-table markdown-body';
    const frame = document.createElement('div');
    frame.className = 'cm-lp-table-frame';
    frame.innerHTML = this.html;
    const button = document.createElement('button');
    button.type = 'button';
    button.className = sourceButtonClass;
    button.textContent = '</>';
    button.title = 'Show table source (Ctrl+/)';
    button.setAttribute('aria-label', 'Show table source');
    button.tabIndex = -1;
    frame.append(button);
    element.append(frame);
    hosts.set(element, this.host);
    this.update(element);
    this.host.draw(element);
    return element;
  }

  /**
   * Draws this table over the one an element shows, changing only the cells that differ.
   * @param element The element, which another table's widget made.
   * @returns Whether it could.
   */
  override updateDOM(element: HTMLElement): boolean {
    const table = element.querySelector('table');
    if (table === null) {
      return false;
    }

    hosts.set(element, this.host);
    for (const cell of this.update(element)) {
      const drawing = drawings.get(cell);
      if (drawing !== undefined) {
        drawCell(cell, drawing);
      }
    }

    return true;
  }

  /** The table's height before it is drawn, so scrolling past unseen tables stays close. */
  override get estimatedHeight(): number {
    return 37 * (this.source.split('\n').length - 1);
  }

  /**
   * Keeps the editor's hands off the box that edits a cell, but for its right-click, which opens the editor's menu,
   * and for files, which the editor takes.
   * @param event The event.
   * @returns Whether the editor ignores it.
   */
  override ignoreEvent(event: Event): boolean {
    const inBox = event.target instanceof Element && event.target.closest('.' + cellBoxClass) !== null;
    return inBox && event.type !== 'contextmenu' && !carriesFiles(event);
  }

  /**
   * Notes what each cell of an element is drawn from now.
   * @param element The widget's element.
   * @returns The cells whose drawing changed, without the one being edited.
   */
  private update(element: HTMLElement): HTMLTableCellElement[] {
    const template = document.createElement('template');
    template.innerHTML = this.html;
    const next = rowElements(template.content);
    const texts = rowsOf(this.source);
    const table = element.querySelector('table');
    const changed: HTMLTableCellElement[] = [];
    if (table === null) {
      return changed;
    }

    reshape(table, next.length, next[0]?.cells.length ?? 0);
    rowElements(table).forEach((row, index) => {
      for (const cell of row.cells) {
        const drawn = next[index]?.cells[cell.cellIndex];
        const old = drawings.get(cell);
        if (drawn === undefined) {
          continue;
        }

        drawings.set(cell, { cell: drawn, text: texts[index]?.[cell.cellIndex] ?? '' });
        cell.style.cssText = drawn.style.cssText;
        if ((plain.has(cell) || old?.cell.innerHTML !== drawn.innerHTML) && !isEdited(cell)) {
          changed.push(cell);
        }
      }
    });
    return changed;
  }
}

/**
 * Tells whether a paste or a drag carries files and no text, as a picture does.
 * @param event The event.
 * @returns Whether it does.
 */
function carriesFiles(event: Event): boolean {
  const carried =
    event instanceof ClipboardEvent ? event.clipboardData : event instanceof DragEvent ? event.dataTransfer : null;
  return carried?.types.includes('Files') === true && !carried.types.includes('text/plain');
}
