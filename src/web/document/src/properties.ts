// Edits front matter properties in place in Live Preview's properties block (docs/SDD.md section 12.30). The host
// writes into the block where each property is written, as offsets from the block's opening fence; this prepares the
// block, with lists in propertyLists.ts and names, the menu and Add property in propertyControls.ts, and edits a
// single value by its type: text and numbers in a box, dates and times in the browser's pickers, a checkbox by a
// click. Each edit is one change to the value's range alone, as a task's checkbox makes one (PRD LIVE-4), so it
// reaches the host as an ordinary edit, joins undo, and a new map redraws the block. Before each edit the front
// matter's text is checked against the hash the host drew it from: an edit made while a newer map is on its way is
// dropped rather than written at offsets the text has outgrown.
import type { EditorView } from '@codemirror/view';
import {
  blockOf,
  editableClass,
  formatOf,
  nameOf,
  openAfterRedraw,
  rangeOf,
  shownOf,
  takePending,
} from './propertyBlock';
import { prepareControls } from './propertyControls';
import { valueChange } from './propertyEdits';
import { canAddTo, openItemBox, prepareList, type Tabber } from './propertyLists';
import { localDateTimeOf, type PropertyKind, toggled, writeValue } from './propertyValues';

/**
 * Tells whether an event belongs to a value being edited or to an editable value, so the editor leaves it to the
 * listeners here rather than moving the cursor into the block's source.
 * @param event The event.
 * @returns Whether it does.
 */
export function isPropertyEvent(event: Event): boolean {
  return event.target instanceof Element && event.target.closest('.' + editableClass) !== null;
}

/**
 * Makes a properties block editable: a click on a single value opens a box in its place, and a checkbox toggles;
 * lists, names, the icon's menu and Add property are prepared by propertyLists.ts and propertyControls.ts. A row the
 * host did not place, and a value only its source can show, stay as they are, and a click on them shows the source.
 * Once an edit's new map has redrawn the block, the box the edit asked for opens again.
 * @param element The block widget's element.
 * @param view The editor.
 */
export function prepareProperties(element: HTMLElement, view: EditorView): void {
  const section = element.querySelector<HTMLElement>('details.markdown-properties[data-content-hash]');
  if (section === null) {
    return;
  }

  const tab: Tabber = (row, step, wrote) => tabFrom(view, element, section, tab, row, step, wrote);
  for (const row of section.querySelectorAll<HTMLElement>('tr[data-name-range]')) {
    prepareValue(view, element, section, row, tab);
    prepareList(view, element, section, row, tab);
  }

  prepareControls(view, element, section);
  const reopen = takePending(view, section);
  if (reopen !== undefined) {
    requestAnimationFrame(() => {
      if (element.isConnected) {
        openBox(view, element, section, tab, reopen.row, reopen.part);
      }
    });
  }
}

/**
 * Opens a row's box: the box that edits its value, or for a list the box that adds an item.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param tab Moves from a box to the next or the previous one.
 * @param row The property's row.
 * @param part Which box to open.
 */
function openBox(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  tab: Tabber,
  row: HTMLElement,
  part: 'value' | 'item',
): void {
  const cell = row.querySelector<HTMLElement>('td');
  if (part === 'item') {
    openItemBox(view, element, section, row, tab);
  } else if (cell !== null && row.dataset['valueRange'] !== undefined) {
    openValueBox(view, element, section, tab, row, cell);
  }
}

/**
 * Moves from a row's box to the next or the previous row that has one, as Tab and Shift+Tab do, skipping checkboxes
 * and what only its source can show; past the last or the first, focus goes back to the editor. When the box's edit
 * was written, the next box opens once the new map has redrawn the block.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param tab Moves from a box to the next or the previous one.
 * @param row The row whose box is closing.
 * @param step 1 for the next row, -1 for the previous.
 * @param wrote Whether the closing box wrote an edit.
 */
function tabFrom(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  tab: Tabber,
  row: HTMLElement,
  step: number,
  wrote: boolean,
): void {
  const rows = [...section.querySelectorAll<HTMLElement>('tr[data-name-range]')].filter(hasBox);
  const next = rows[rows.indexOf(row) + step];
  if (next === undefined || rows.indexOf(row) === -1) {
    view.focus();
    return;
  }

  const part = next.dataset['propertyKind'] === 'list' ? 'item' : 'value';
  if (wrote) {
    openAfterRedraw(view, nameOf(next), part);
  } else {
    openBox(view, element, section, tab, next, part);
  }
}

/**
 * Tells whether a row has a box that Tab reaches: a single value that is not a checkbox, or a list that takes items.
 * @param row The property's row.
 * @returns Whether it has.
 */
function hasBox(row: HTMLElement): boolean {
  if (row.dataset['propertyKind'] === 'list') {
    return canAddTo(row);
  }

  return row.dataset['valueRange'] !== undefined && row.querySelector('input[type="checkbox"]') === null;
}

/**
 * Makes a row's single value editable, when the host placed one and it is not a list.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param tab Moves from a box to the next or the previous one.
 */
function prepareValue(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  tab: Tabber,
): void {
  const cell = row.querySelector<HTMLElement>('td');
  const box = cell?.querySelector<HTMLInputElement>('input[type="checkbox"]') ?? null;
  if (cell === null || row.dataset['valueRange'] === undefined || row.dataset['propertyKind'] === 'list') {
    return;
  }

  cell.classList.add(editableClass);
  if (box !== null) {
    box.disabled = false;
    box.addEventListener('change', () => toggle(view, element, section, row, box));
    return;
  }

  cell.addEventListener('mousedown', (event) => {
    if (!(event.target instanceof Element && event.target.closest('.markpad-property-editor') !== null)) {
      event.preventDefault();
      openValueBox(view, element, section, tab, row, cell);
    }
  });
}

/**
 * Writes a checkbox's new state, after the box has turned over. When the block is out of date, the box turns back.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param box The checkbox.
 */
function toggle(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  box: HTMLInputElement,
): void {
  const block = blockOf(view, element, section);
  const range = rangeOf(row.dataset['valueRange']);
  const change =
    block === undefined || range === undefined
      ? undefined
      : valueChange(
          view.state,
          block,
          range,
          toggled(view.state.sliceDoc(block.start + range[0], block.start + range[1])),
        );
  if (change === undefined) {
    box.checked = !box.checked;
    return;
  }

  view.dispatch({ changes: change, userEvent: 'input.property' });
}

/**
 * Opens a box in place of a value, which writes the value on Enter, on Tab or Shift+Tab, which then move to the next
 * or the previous box, or when it loses focus, and puts it back on Escape. A value that is not one of the property's
 * type keeps the box open on Enter or Tab, marked invalid, and is put back when the box loses focus.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param tab Moves from a box to the next or the previous one.
 * @param row The property's row.
 * @param cell The value's cell.
 */
function openValueBox(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  tab: Tabber,
  row: HTMLElement,
  cell: HTMLElement,
): void {
  const kind = (row.dataset['propertyKind'] ?? 'text') as PropertyKind;
  const shown = shownOf(cell);
  const input = boxFor(kind, shown, row.querySelector('th')?.textContent ?? '');
  const initial = input.value;
  const before = [...cell.childNodes];
  let done = false;
  let wrote = false;
  const finish = (commit: boolean): boolean => {
    const written = commit && input.value !== initial ? writeValue(input.value, kind, formatOf(section)) : null;
    if (done || written === undefined) {
      input.setAttribute('aria-invalid', String(written === undefined));
      return done;
    }

    done = true;
    const block = blockOf(view, element, section);
    const range = rangeOf(row.dataset['valueRange']);
    const change =
      written === null || block === undefined || range === undefined
        ? undefined
        : valueChange(view.state, block, range, written);
    cell.replaceChildren(...(change === undefined ? before : [shownValue(input.value)]));
    if (change !== undefined) {
      wrote = true;
      view.dispatch({ changes: change, userEvent: 'input.property' });
    }

    return true;
  };
  input.addEventListener('keydown', (key) => {
    if (key.key === 'Enter' || key.key === 'Escape') {
      key.preventDefault();
      if (finish(key.key === 'Enter')) {
        view.focus();
      }
    } else if (key.key === 'Tab') {
      key.preventDefault();
      if (finish(true)) {
        tab(row, key.shiftKey ? -1 : 1, wrote);
      }
    }
  });
  input.addEventListener('blur', () => finish(true) || finish(false));
  cell.replaceChildren(input);
  input.focus();
  input.select();
}

/**
 * Makes the box that edits a value of a type: a date or date-and-time picker for a date or a time the picker can
 * show, and a text box otherwise.
 * @param kind The property's type.
 * @param shown The value as the block shows it, empty for none.
 * @param name The property's name, which labels the box.
 * @returns The box, holding the value.
 */
function boxFor(kind: PropertyKind, shown: string, name: string): HTMLInputElement {
  const input = document.createElement('input');
  input.className = 'markpad-property-editor';
  input.setAttribute('aria-label', name);
  input.type = 'text';
  input.value = shown;
  if (kind === 'date' && /^(?:[0-9]{4}-[0-9]{2}-[0-9]{2})?$/.test(shown)) {
    input.type = 'date';
  } else if (kind === 'datetime' && (shown === '' || localDateTimeOf(shown) !== undefined)) {
    input.type = 'datetime-local';
    input.value = localDateTimeOf(shown) ?? '';
  } else if (kind === 'number') {
    input.inputMode = 'decimal';
  }

  return input;
}

/**
 * Shows a value as the block shows one, until the new map redraws the block.
 * @param text The value, empty for none.
 * @returns The element.
 */
function shownValue(text: string): HTMLElement {
  const span = document.createElement('span');
  span.className = text === '' ? 'markdown-properties-empty' : 'markdown-properties-value';
  span.textContent = text === '' ? 'Empty' : text;
  return span;
}
