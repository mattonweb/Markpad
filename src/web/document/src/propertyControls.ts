// The controls around a properties block's values in Live Preview (docs/SDD.md section 12.30, steps C and D), as
// Obsidian has them: a click on a property's name renames it; its type's icon becomes a button that opens the
// property's menu, with Property type and Remove (propertyMenu.ts); and a row at the foot adds a property, then opens
// its value.
// The heading and a row the host did not place still show the source when clicked.
import type { ChangeSpec } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import { blockOf, editableClass, nameOf, offsetOf, openAfterRedraw, rangeOf } from './propertyBlock';
import { addPropertyChange, removePropertyChange, renameChange } from './propertyEdits';
import { itemTextsOf } from './propertyLists';
import { type MenuEntry, menuClass, menuOf } from './propertyMenu';
import { propertyKinds, type TypedProperty, typeChange } from './propertyTypes';
import type { PropertyKind } from './propertyValues';

/** What the menu calls each type, as Obsidian does. */
const kindLabels: Readonly<Record<PropertyKind, string>> = {
  text: 'Text',
  list: 'List',
  number: 'Number',
  checkbox: 'Checkbox',
  date: 'Date',
  datetime: 'Date & time',
};

/**
 * Adds the controls to a properties block: a menu button and a renamable name on each placed row, and Add property
 * when a new property can go in.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 */
export function prepareControls(view: EditorView, element: HTMLElement, section: HTMLElement): void {
  for (const row of section.querySelectorAll<HTMLElement>('tr[data-name-range]')) {
    const heading = row.querySelector<HTMLElement>('th');
    if (heading === null) {
      continue;
    }

    const button = menuButton(view, element, section, row);
    heading.classList.add(editableClass);
    heading.prepend(button);
    heading.addEventListener('mousedown', (event) => {
      if (event.target instanceof Element && event.target.closest('button, input') === null) {
        event.preventDefault();
        openNameBox(view, element, section, row, heading, button);
      }
    });
  }

  const insertAt = offsetOf(section.dataset['insertAt']);
  const body = section.querySelector('tbody');
  if (insertAt !== undefined && body !== null) {
    body.append(addRow(view, element, section, insertAt));
  }
}

/**
 * Makes the button on a property's icon, which opens and closes its menu.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @returns The button.
 */
function menuButton(view: EditorView, element: HTMLElement, section: HTMLElement, row: HTMLElement): HTMLElement {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'markpad-property-icon';
  button.setAttribute('aria-label', `${nameOf(row)} property menu`);
  button.setAttribute('aria-haspopup', 'menu');
  button.addEventListener('mousedown', (event) => event.preventDefault());
  button.addEventListener('click', () => {
    const open = row.querySelector('.' + menuClass);
    if (open !== null) {
      // Focus leaves the menu first, so its focusout closes it rather than a removal of the focused item.
      button.focus();
      open.remove();
      button.setAttribute('aria-expanded', 'false');
      return;
    }

    const remove = (): void => {
      const block = blockOf(view, element, section);
      const entry = rangeOf(row.dataset['entryRange']);
      const change =
        block === undefined || entry === undefined
          ? undefined
          : removePropertyChange(view.state, block, entry);
      if (change !== undefined) {
        row.remove();
        view.dispatch({ changes: change, userEvent: 'input.property' });
      }
    };
    const entries: MenuEntry[] = [
      { label: 'Property type', submenu: typeEntries(view, element, section, row) },
      { label: 'Remove', act: remove, danger: true },
    ];
    button.after(menuOf(view, entries));
    button.setAttribute('aria-expanded', 'true');
  });
  return button;
}

/**
 * Makes the Property type submenu's items: each type, the property's own ticked, and those its value cannot hold
 * unavailable. Choosing one rewrites the value as that type; choosing the property's own only closes the menu.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @returns The items.
 */
function typeEntries(view: EditorView, element: HTMLElement, section: HTMLElement, row: HTMLElement): MenuEntry[] {
  const block = blockOf(view, element, section);
  const property = typedPropertyOf(row);
  return propertyKinds.map((kind) => {
    const change =
      block === undefined || property === undefined ? undefined : typeChange(view.state, block, property, kind);
    const write = (): void => {
      if (change !== undefined) {
        view.dispatch({ changes: change, userEvent: 'input.property' });
      }
    };
    const own = kind === property?.kind;
    return { label: kindLabels[kind], act: write, checked: own, disabled: change === undefined && !own };
  });
}

/**
 * Reads a property's type, where it is written and its value as its row shows it.
 * @param row The property's row.
 * @returns The property, or `undefined` when the host did not place it.
 */
function typedPropertyOf(row: HTMLElement): TypedProperty | undefined {
  const name = rangeOf(row.dataset['nameRange']);
  const entry = rangeOf(row.dataset['entryRange']);
  const kind = row.dataset['propertyKind'] ?? 'text';
  if (name === undefined || entry === undefined || !propertyKinds.includes(kind as PropertyKind)) {
    return undefined;
  }

  return {
    kind: kind as PropertyKind,
    name,
    entry,
    value: rangeOf(row.dataset['valueRange']),
    text: shownText(row),
    items: itemTextsOf(row),
  };
}

/**
 * Gets a single value as its row shows it: `true` or `false` for a checkbox, and empty for none.
 * @param row The property's row.
 * @returns The value.
 */
function shownText(row: HTMLElement): string {
  const cell = row.querySelector('td');
  const box = cell?.querySelector<HTMLInputElement>('input[type="checkbox"]') ?? null;
  if (box !== null) {
    return String(box.checked);
  }

  return cell?.querySelector('.markdown-properties-empty') === null ? (cell.textContent ?? '') : '';
}

/**
 * Opens a box in place of a property's name, which renames it on Enter or when it loses focus, and puts it back on
 * Escape. A name that is empty or another property's keeps the box open on Enter, marked invalid.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param heading The name's cell.
 * @param button The menu button, which stays.
 */
function openNameBox(
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  heading: HTMLElement,
  button: HTMLElement,
): void {
  const name = nameOf(row);
  const before = [...heading.childNodes];
  const input = nameBox(name, 'Property name');
  editInPlace(view, input, (text) => {
    const block = blockOf(view, element, section);
    const range = rangeOf(row.dataset['nameRange']);
    if (text.trim() === '' || text.trim() === name) {
      return null;
    }

    return block === undefined || range === undefined
      ? undefined
      : renameChange(view.state, block, range, text, namesIn(section));
  }, (change) => heading.replaceChildren(...(change === undefined ? before : [button, input.value.trim()])));
  heading.replaceChildren(button, input);
  input.focus();
  input.select();
}

/**
 * Makes the row at the block's foot that adds a property: a click opens a box for its name, and the new property's
 * value opens once the block is redrawn.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param insertAt Where a new property's line goes.
 * @returns The row.
 */
function addRow(view: EditorView, element: HTMLElement, section: HTMLElement, insertAt: number): HTMLElement {
  const row = document.createElement('tr');
  const cell = document.createElement('td');
  row.className = 'markpad-property-add';
  cell.colSpan = 2;
  cell.classList.add(editableClass);
  cell.textContent = '+ Add property';
  cell.addEventListener('mousedown', (event) => {
    if (event.target instanceof HTMLInputElement) {
      return;
    }

    event.preventDefault();
    const input = nameBox('', 'New property name');
    editInPlace(view, input, (text) => {
      const block = blockOf(view, element, section);
      if (text.trim() === '') {
        return null;
      }

      const change =
        block === undefined
          ? undefined
          : addPropertyChange(view.state, block, insertAt, text, namesIn(section));
      if (change !== undefined) {
        openAfterRedraw(view, text.trim(), 'value');
      }

      return change;
    }, () => cell.replaceChildren('+ Add property'));
    cell.replaceChildren(input);
    input.focus();
  });
  row.append(cell);
  return row;
}

/**
 * Runs a box that edits in place: Enter or leaving the box writes its change, and Escape, or leaving it when there
 * is nothing to write, puts back what was there. Enter with text that cannot be written, such as a name already
 * used, marks the box invalid and keeps it open; leaving it then puts back what was there.
 * @param view The editor.
 * @param input The box.
 * @param changeOf Gets the change for the box's text: `null` when there is nothing to write, and `undefined` when
 * the text cannot be written.
 * @param closed Puts the cell back, given the change written, if any.
 */
function editInPlace(
  view: EditorView,
  input: HTMLInputElement,
  changeOf: (text: string) => ChangeSpec | null | undefined,
  closed: (change: ChangeSpec | undefined) => void,
): void {
  let done = false;
  const finish = (commit: boolean): void => {
    if (done) {
      return;
    }

    const change = commit ? changeOf(input.value) : null;
    input.setAttribute('aria-invalid', String(change === undefined));
    if (change === undefined && document.activeElement === input) {
      return;
    }

    done = true;
    closed(change ?? undefined);
    if (change !== undefined && change !== null) {
      view.dispatch({ changes: change, userEvent: 'input.property' });
    }
  };
  input.addEventListener('keydown', (key) => {
    if (key.key === 'Enter' || key.key === 'Escape') {
      key.preventDefault();
      finish(key.key === 'Enter');
      if (done) {
        view.focus();
      }
    }
  });
  input.addEventListener('blur', () => finish(input.isConnected));
}

/**
 * Makes a box for a property's name.
 * @param value The name it starts with.
 * @param label What the box is for.
 * @returns The box.
 */
function nameBox(value: string, label: string): HTMLInputElement {
  const input = document.createElement('input');
  input.className = 'markpad-property-editor markpad-property-name-editor';
  input.type = 'text';
  input.value = value;
  input.setAttribute('aria-label', label);
  return input;
}

/**
 * Gets the names the block shows, which a new or renamed property may not repeat.
 * @param section The properties section.
 * @returns The names.
 */
function namesIn(section: HTMLElement): string[] {
  return [...section.querySelectorAll<HTMLElement>('tbody > tr:not(.markpad-property-add)')].map(nameOf);
}
