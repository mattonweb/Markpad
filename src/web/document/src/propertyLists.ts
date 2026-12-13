// Edits a list property's items in Live Preview's properties block (docs/SDD.md section 12.30, step C), as Obsidian
// does: each pill has an x that removes it, and a click on the list opens a box after the pills that adds an item on
// Enter or when it loses focus with text in it; Backspace in the empty box removes the last item. Enter and Backspace
// keep the box open across the block's redraw, so items can be typed one after another; Tab and Shift+Tab add what is
// typed and move to the next or the previous box.
import type { EditorView } from '@codemirror/view';
import { blockOf, editableClass, nameOf, offsetOf, openAfterRedraw, ownText, rangeOf } from './propertyBlock';
import { addItemChange, isRewritable, type ListPlace, removeItemChange } from './propertyEdits';

/**
 * Moves from a row's box to the next or the previous row's, as Tab and Shift+Tab do.
 * @param row The row whose box is closing.
 * @param step 1 for the next row, -1 for the previous.
 * @param wrote Whether the closing box wrote an edit, so the next box waits for the block's redraw.
 */
export type Tabber = (row: HTMLElement, step: number, wrote: boolean) => void;

/** The class of a box that adds an item. */
const itemBoxClass = 'markpad-property-item-editor';

/**
 * Reads where a list and its items are written from a row the host placed.
 * @param row The property's row.
 * @returns The list, or `undefined` when the row is not a placed list.
 */
export function listOf(row: HTMLElement): ListPlace | undefined {
  const style = row.dataset['list'];
  if (style !== 'lines' && style !== 'brackets') {
    return undefined;
  }

  return {
    style,
    range: rangeOf(row.dataset['listRange']),
    insertAt: offsetOf(row.dataset['itemInsertAt']),
    prefix: row.dataset['itemPrefix'] ?? '',
    items: pillsOf(row).map((pill) => ({
      value: rangeOf(pill.dataset['valueRange']),
      entry: rangeOf(pill.dataset['entryRange']),
    })),
  };
}

/**
 * Tells whether a list can take a new item: a list of lines with a place for one, or a list in brackets whose items
 * are each one value.
 * @param row The property's row.
 * @returns Whether it can.
 */
export function canAddTo(row: HTMLElement): boolean {
  const list = listOf(row);
  if (list === undefined) {
    return false;
  }

  return list.style === 'lines' ? list.insertAt !== undefined : isRewritable(list);
}

/**
 * Reads a list's items as its pills show them, when each is one value.
 * @param row The property's row.
 * @returns The items, or `undefined` when the row is not a placed list or an item is only its source.
 */
export function itemTextsOf(row: HTMLElement): readonly string[] | undefined {
  const list = listOf(row);
  if (list === undefined || list.items.some((item) => item.value === undefined)) {
    return undefined;
  }

  return pillsOf(row).map(ownText);
}

/**
 * Makes a list's items removable and the list able to take new ones, as far as the host placed them.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param tab Moves from a box to the next or the previous one.
 */
export function prepareList(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  tab: Tabber,
): void {
  const list = listOf(row);
  const cell = row.querySelector<HTMLElement>('td');
  if (list === undefined || cell === null) {
    return;
  }

  const canAdd = canAddTo(row);
  let removable = false;
  pillsOf(row).forEach((pill, index) => {
    if (list.style === 'lines' ? list.items[index]?.entry !== undefined : isRewritable(list)) {
      pill.append(removeButton(view, element, section, row, pill, index));
      removable = true;
    }
  });
  if (canAdd || removable) {
    cell.classList.add(editableClass);
  }

  if (canAdd) {
    cell.addEventListener('mousedown', (event) => {
      if (event.target instanceof Element && event.target.closest('button, input') === null) {
        event.preventDefault();
        openItemBox(view, element, section, row, tab);
      }
    });
  }
}

/**
 * Opens the box that adds an item after a list's pills, or focuses it when it is open.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param tab Moves from a box to the next or the previous one.
 */
export function openItemBox(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  tab: Tabber,
): void {
  const cell = row.querySelector<HTMLElement>('td');
  const open = cell?.querySelector<HTMLInputElement>('.' + itemBoxClass) ?? null;
  if (cell === null || open !== null) {
    open?.focus();
    return;
  }

  const input = document.createElement('input');
  input.className = `markpad-property-editor ${itemBoxClass}`;
  input.type = 'text';
  input.setAttribute('aria-label', `Add to ${nameOf(row)}`);
  const add = (keepOpen: boolean): boolean => {
    const block = blockOf(view, element, section);
    const list = listOf(row);
    const change =
      block === undefined || list === undefined
        ? undefined
        : addItemChange(view.state, block, list, input.value);
    input.setAttribute('aria-invalid', String(change === undefined));
    if (change === undefined) {
      return false;
    }

    input.before(pillOf(input.value.trim()));
    input.value = '';
    if (keepOpen) {
      openAfterRedraw(view, nameOf(row), 'item');
    }

    view.dispatch({ changes: change, userEvent: 'input.property' });
    return true;
  };
  input.addEventListener('keydown', (key) => {
    if (key.key !== 'Tab') {
      onItemKey(key, view, element, section, row, input, add);
      return;
    }

    key.preventDefault();
    const wrote = input.value.trim() !== '' && add(false);
    if (wrote || input.value.trim() === '') {
      input.blur();
      tab(row, key.shiftKey ? -1 : 1, wrote);
    }
  });
  input.addEventListener('blur', () => {
    if (input.isConnected && input.value.trim() !== '') {
      add(false);
    }

    input.remove();
  });
  cell.append(input);
  input.focus();
}

/**
 * Answers a key in the box that adds an item: Enter adds the text, Escape closes the box, and Backspace in an empty
 * box removes the last item.
 * @param key The key's event.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param input The box.
 * @param add Adds the box's text, keeping the box open when asked; tells whether it did.
 */
function onItemKey(
  key: KeyboardEvent,
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  input: HTMLInputElement,
  add: (keepOpen: boolean) => boolean,
): void {
  if (key.key === 'Enter') {
    key.preventDefault();
    if (input.value.trim() !== '') {
      add(true);
    }
  } else if (key.key === 'Escape') {
    key.preventDefault();
    input.value = '';
    view.focus();
  } else if (key.key === 'Backspace' && input.value === '') {
    key.preventDefault();
    const pills = pillsOf(row);
    const last = pills[pills.length - 1];
    if (last !== undefined && removeItem(view, element, section, row, last, pills.length - 1)) {
      openAfterRedraw(view, nameOf(row), 'item');
    }
  }
}

/**
 * Makes a pill's x, which removes its item.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param pill The item's pill.
 * @param index The item's position.
 * @returns The button.
 */
function removeButton(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  pill: HTMLElement,
  index: number,
): HTMLButtonElement {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'markpad-property-remove';
  button.setAttribute('aria-label', `Remove ${pill.textContent ?? ''}`);
  button.textContent = '×';
  button.addEventListener('mousedown', (event) => event.preventDefault());
  button.addEventListener('click', () => removeItem(view, element, section, row, pill, index));
  return button;
}

/**
 * Removes an item, and its pill until the new map redraws the block.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param pill The item's pill.
 * @param index The item's position.
 * @returns Whether it was removed.
 */
function removeItem(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  pill: HTMLElement,
  index: number,
): boolean {
  const block = blockOf(view, element, section);
  const list = listOf(row);
  const change =
    block === undefined || list === undefined
      ? undefined
      : removeItemChange(view.state, block, list, index);
  if (change === undefined) {
    return false;
  }

  pill.remove();
  view.dispatch({ changes: change, userEvent: 'input.property' });
  return true;
}

/**
 * Gets a list's pills, one an item, in order.
 * @param row The property's row.
 * @returns The pills.
 */
function pillsOf(row: HTMLElement): HTMLElement[] {
  return [...row.querySelectorAll<HTMLElement>('td > .markdown-properties-value')];
}

/**
 * Shows a new item as a pill, until the new map redraws the block.
 * @param text The item.
 * @returns The pill.
 */
function pillOf(text: string): HTMLElement {
  const span = document.createElement('span');
  span.className = 'markdown-properties-value';
  span.textContent = text;
  return span;
}
