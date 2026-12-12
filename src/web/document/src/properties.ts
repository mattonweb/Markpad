// Edits front matter properties in place in Live Preview's properties block (docs/SDD.md section 12.30). The host
// writes into the block where each property is written, as offsets from the block's opening fence; this edits a
// single value by its type: text and numbers in a box, dates and times in the browser's pickers, a checkbox by a
// click. Each edit is one change to the value's range alone, as a task's checkbox makes one (PRD LIVE-4), so it
// reaches the host as an ordinary edit, joins undo, and a new map redraws the block. Before each edit the front
// matter's text is checked against the hash the host drew it from: an edit made while a newer map is on its way is
// dropped rather than written at offsets the text has outgrown.
import type { ChangeSpec, EditorState } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import {
  contentHash,
  localDateTimeOf,
  type PropertyFormat,
  type PropertyKind,
  toggled,
  writeValue,
} from './propertyValues';

/** The class of a value the user can edit, and of everything in it. */
const editableClass = 'markpad-property-editable';

/** What the block says about the front matter it was drawn from. */
export interface PropertiesBlock {
  /** Where the block starts in the editor's text now: its opening fence. */
  readonly start: number;

  /** The front matter's language. */
  readonly format: PropertyFormat;

  /** The front matter's text between its fences, as offsets from the block's start. */
  readonly content: readonly [number, number];

  /** The hash of that text when the block was drawn. */
  readonly hash: string;
}

/**
 * Reads a range attribute, written `from,to`.
 * @param attribute The attribute's value.
 * @returns The range, or `undefined` when there is none.
 */
export function rangeOf(attribute: string | undefined): readonly [number, number] | undefined {
  const parts = /^([0-9]+),([0-9]+)$/.exec(attribute ?? '');
  return parts === null ? undefined : [Number(parts[1]), Number(parts[2])];
}

/**
 * Tells whether the front matter still holds the text the block was drawn from.
 * @param state The editor state.
 * @param block The block.
 * @returns Whether it does.
 */
export function isCurrent(state: EditorState, block: PropertiesBlock): boolean {
  const from = block.start + block.content[0];
  const to = block.start + block.content[1];
  return to <= state.doc.length && contentHash(state.sliceDoc(from, to)) === block.hash;
}

/**
 * Gets the change that writes a value in place of another. A YAML property with no value has an empty range right
 * after its colon, so a value written there gets a space before it; clearing a YAML value takes the spaces before it
 * too, leaving `key:`.
 * @param state The editor state.
 * @param block The block.
 * @param range The value's range, as offsets from the block's start.
 * @param insert The value to write, as `writeValue` wrote it.
 * @returns The change, or `undefined` when there is nothing to change or the block is out of date.
 */
export function valueChange(
  state: EditorState,
  block: PropertiesBlock,
  range: readonly [number, number],
  insert: string,
): ChangeSpec | undefined {
  if (!isCurrent(state, block)) {
    return undefined;
  }

  const from = block.start + range[0];
  const to = block.start + range[1];
  if (from === to) {
    return insert === '' ? undefined : { from, to, insert: ' ' + insert };
  }

  if (insert !== '') {
    return { from, to, insert };
  }

  let start = from;
  while (start > 0 && state.sliceDoc(start - 1, start) === ' ') {
    start--;
  }

  return { from: start, to, insert: '' };
}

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
 * Makes a properties block's single values editable: a click on one opens a box in its place, and a checkbox toggles.
 * A row the host did not place, a list, and a value only its source can show stay as they are, and a click on them
 * shows the source.
 * @param element The block widget's element.
 * @param view The editor.
 */
export function prepareProperties(element: HTMLElement, view: EditorView): void {
  const section = element.querySelector<HTMLElement>('details.markdown-properties[data-content-hash]');
  if (section === null) {
    return;
  }

  for (const row of section.querySelectorAll<HTMLElement>('tr[data-value-range]')) {
    const cell = row.querySelector<HTMLElement>('td');
    const box = cell?.querySelector<HTMLInputElement>('input[type="checkbox"]') ?? null;
    if (cell === null || row.dataset['propertyKind'] === 'list') {
      continue;
    }

    cell.classList.add(editableClass);
    if (box !== null) {
      box.disabled = false;
      box.addEventListener('change', () => toggle(view, element, section, row, box));
    } else {
      cell.addEventListener('mousedown', (event) => startEditing(event, view, element, section, row, cell));
    }
  }
}

/**
 * Reads what the block says about its front matter, and where it starts now.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @returns The block, or `undefined` when the section says too little.
 */
function blockOf(view: EditorView, element: HTMLElement, section: HTMLElement): PropertiesBlock | undefined {
  const content = rangeOf(section.dataset['contentRange']);
  const hash = section.dataset['contentHash'];
  if (content === undefined || hash === undefined) {
    return undefined;
  }

  return { start: view.posAtDOM(element), format: formatOf(section), content, hash };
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
 * Opens a box in place of a value, which writes the value on Enter or when it loses focus, and puts it back on
 * Escape. A value that is not one of the property's type keeps the box open on Enter, marked invalid, and is put back
 * when the box loses focus.
 * @param event The press on the value.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @param row The property's row.
 * @param cell The value's cell.
 */
function startEditing(
  event: MouseEvent,
  view: EditorView,
  element: HTMLElement,
  section: HTMLElement,
  row: HTMLElement,
  cell: HTMLElement,
): void {
  if (event.target instanceof HTMLInputElement) {
    return;
  }

  event.preventDefault();
  const kind = (row.dataset['propertyKind'] ?? 'text') as PropertyKind;
  const shown = cell.querySelector('.markdown-properties-empty') === null ? (cell.textContent ?? '') : '';
  const input = boxFor(kind, shown, row.querySelector('th')?.textContent ?? '');
  const initial = input.value;
  const before = [...cell.childNodes];
  let done = false;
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
 * Gets the front matter's language.
 * @param section The properties section.
 * @returns The language.
 */
function formatOf(section: HTMLElement): PropertyFormat {
  return section.dataset['format'] === 'toml' ? 'toml' : 'yaml';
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
