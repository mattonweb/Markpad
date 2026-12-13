// Builds the changes that edit a properties block in Live Preview (docs/SDD.md section 12.30): a single value
// written in place (step B); removing and adding a list's items, renaming a property, adding one and removing one
// (step C). Each is one change to the front matter's text, built from where the host says each part is written, and
// none is built when the text has changed since the block was drawn. Every function here is pure, so the controls
// that call them stay thin.
import type { ChangeSpec, EditorState } from '@codemirror/state';
import { isCurrent, type PropertiesBlock } from './propertyBlock';
import { type PropertyFormat, tomlString, yamlFlowText, yamlText } from './propertyValues';

/** A range, as offsets from the block's start. */
type Range = readonly [number, number];

/** Where one list item is written. */
export interface ItemPlace {
  /** The item's text, with its quotes, when it can be edited as one value. */
  readonly value: Range | undefined;

  /** The item's whole line with its newline, in a list of lines. */
  readonly entry: Range | undefined;
}

/** Where a list and its items are written. */
export interface ListPlace {
  /** Whether the list is written one item a line, or in brackets. */
  readonly style: 'lines' | 'brackets';

  /** The brackets and everything between them, for a list in brackets. */
  readonly range: Range | undefined;

  /** Where a new item's line goes, for a list of lines that can take one. */
  readonly insertAt: number | undefined;

  /** What starts each item's line, such as `  - `. */
  readonly prefix: string;

  /** The items, in order. */
  readonly items: readonly ItemPlace[];
}

/** A key TOML accepts without quotes. */
const bareTomlKey = /^[A-Za-z0-9_-]+$/;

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
 * Tells whether a list in brackets can be edited item by item: each of its items is one value.
 * @param list The list.
 * @returns Whether it can.
 */
export function isRewritable(list: ListPlace): boolean {
  return list.style === 'brackets' && list.range !== undefined && list.items.every((item) => item.value !== undefined);
}

/**
 * Gets the change that removes one item from a list: in a list of lines its line; in brackets the item with the
 * comma that parts it from the next, or from the one before when it is the last, or its whole line, with a comment on
 * it, when it has a line of its own. Everything else in the brackets stays as written.
 * @param state The editor state.
 * @param block The block.
 * @param list The list.
 * @param index The item's position.
 * @returns The change, or `undefined` when the item cannot be removed or the block is out of date.
 */
export function removeItemChange(
  state: EditorState,
  block: PropertiesBlock,
  list: ListPlace,
  index: number,
): ChangeSpec | undefined {
  const item = list.items[index];
  if (item === undefined || !isCurrent(state, block)) {
    return undefined;
  }

  if (list.style === 'lines') {
    return item.entry === undefined ? undefined : deletion(block, item.entry);
  }

  const values = valuesOf(block, list);
  const value = values?.[index];
  if (values === undefined || value === undefined) {
    return undefined;
  }

  const own = ownLines(state, value);
  const next = values[index + 1];
  const previous = values[index - 1];
  if (own !== undefined) {
    return { from: own[0], to: own[1], insert: '' };
  }

  if (next !== undefined) {
    return { from: value[0], to: next[0], insert: '' };
  }

  return { from: previous?.[1] ?? value[0], to: value[1], insert: '' };
}

/**
 * Gets the change that adds an item at the end of a list, written so it reads back as text: in brackets after the
 * last item, on a line of its own like it when it has one.
 * @param state The editor state.
 * @param block The block.
 * @param list The list.
 * @param text The item as typed.
 * @returns The change, or `undefined` when the text is empty, the list cannot take an item or the block is out of
 * date.
 */
export function addItemChange(
  state: EditorState,
  block: PropertiesBlock,
  list: ListPlace,
  text: string,
): ChangeSpec | undefined {
  const trimmed = text.trim();
  if (trimmed === '' || !isCurrent(state, block)) {
    return undefined;
  }

  if (list.style === 'lines') {
    const at = list.insertAt;
    return at === undefined ? undefined : { from: block.start + at, insert: `${list.prefix}${yamlText(trimmed)}\n` };
  }

  const values = valuesOf(block, list);
  const added = block.format === 'toml' ? tomlString(trimmed) : yamlFlowText(trimmed);
  if (values === undefined || list.range === undefined) {
    return undefined;
  }

  const last = values[values.length - 1];
  return last === undefined ? { from: block.start + list.range[0] + 1, insert: added } : appended(state, last, added);
}

/**
 * Gets the change that renames a property.
 * @param state The editor state.
 * @param block The block.
 * @param name The name's range, with its quotes.
 * @param text The new name as typed.
 * @param taken The names the block already shows, which a new name may not repeat.
 * @returns The change, or `undefined` when the name is empty, taken or unchanged, or the block is out of date.
 */
export function renameChange(
  state: EditorState,
  block: PropertiesBlock,
  name: Range,
  text: string,
  taken: readonly string[],
): ChangeSpec | undefined {
  const trimmed = text.trim();
  if (trimmed === '' || taken.includes(trimmed) || !isCurrent(state, block)) {
    return undefined;
  }

  return { from: block.start + name[0], to: block.start + name[1], insert: propertyKey(trimmed, block.format) };
}

/**
 * Gets the change that adds a property with no value, on its own line where the host says a new one goes: `key:` in
 * YAML, and `key = ""` in TOML, which has no empty value.
 * @param state The editor state.
 * @param block The block.
 * @param insertAt Where the new line goes.
 * @param text The name as typed.
 * @param taken The names the block already shows.
 * @returns The change, or `undefined` when the name is empty or taken, or the block is out of date.
 */
export function addPropertyChange(
  state: EditorState,
  block: PropertiesBlock,
  insertAt: number,
  text: string,
  taken: readonly string[],
): ChangeSpec | undefined {
  const trimmed = text.trim();
  if (trimmed === '' || taken.includes(trimmed) || !isCurrent(state, block)) {
    return undefined;
  }

  const key = propertyKey(trimmed, block.format);
  return { from: block.start + insertAt, insert: block.format === 'toml' ? `${key} = ""\n` : `${key}:\n` };
}

/**
 * Gets the change that removes a property, with all of its lines.
 * @param state The editor state.
 * @param block The block.
 * @param entry The property's lines.
 * @returns The change, or `undefined` when the block is out of date.
 */
export function removePropertyChange(state: EditorState, block: PropertiesBlock, entry: Range): ChangeSpec | undefined {
  return isCurrent(state, block) ? deletion(block, entry) : undefined;
}

/**
 * Writes a property's name as a key: plain when YAML reads it back as the same text, and for TOML bare when it is
 * letters, digits, `_` and `-`, and quoted otherwise.
 * @param name The name, trimmed and not empty.
 * @param format The front matter's language.
 * @returns The key.
 */
export function propertyKey(name: string, format: PropertyFormat): string {
  if (format === 'yaml') {
    return yamlText(name);
  }

  return bareTomlKey.test(name) ? name : tomlString(name);
}

/**
 * Gets where each item of a list in brackets is written, in the editor's text.
 * @param block The block.
 * @param list The list.
 * @returns The items' ranges, or `undefined` when an item is only its source.
 */
function valuesOf(block: PropertiesBlock, list: ListPlace): Range[] | undefined {
  if (!isRewritable(list)) {
    return undefined;
  }

  return list.items.map((item) => {
    const value = item.value ?? [0, 0];
    return [block.start + value[0], block.start + value[1]] as const;
  });
}

/**
 * Gets an item's own lines in brackets written one item a line: from the start of its line to the end of its last,
 * when nothing comes before it on its line and only a comma and a comment come after it.
 * @param state The editor state.
 * @param value The item's range in the editor's text.
 * @returns The lines with their newline, or `undefined` when the item shares a line.
 */
function ownLines(state: EditorState, value: Range): Range | undefined {
  const first = state.doc.lineAt(value[0]);
  const last = state.doc.lineAt(value[1]);
  const before = state.sliceDoc(first.from, value[0]);
  const after = state.sliceDoc(value[1], last.to);
  if (/\S/.test(before) || !/^\s*,?\s*(?:#.*)?$/.test(after)) {
    return undefined;
  }

  return [first.from, Math.min(last.to + 1, state.doc.length)];
}

/**
 * Gets the change that adds an item after the last in brackets: after a comma on the same line, or on a line of its
 * own with the last item's indent when that has one, with a comma after the last item if it has none and after the
 * new one if the last had one.
 * @param state The editor state.
 * @param last The last item's range in the editor's text.
 * @param added The new item, as written.
 * @returns The change.
 */
function appended(state: EditorState, last: Range, added: string): ChangeSpec {
  const own = ownLines(state, last);
  if (own === undefined) {
    return { from: last[1], insert: `, ${added}` };
  }

  const line = state.doc.lineAt(last[0]);
  const indent = state.sliceDoc(line.from, last[0]);
  const comma = /^\s*,/.test(state.sliceDoc(last[1], state.doc.lineAt(last[1]).to));
  const item = { from: own[1], insert: `${indent}${added}${comma ? ',' : ''}\n` };
  return comma ? item : [{ from: last[1], insert: ',' }, item];
}

/**
 * Gets the change that deletes a range.
 * @param block The block.
 * @param range The range.
 * @returns The change.
 */
function deletion(block: PropertiesBlock, range: Range): ChangeSpec {
  return { from: block.start + range[0], to: block.start + range[1], insert: '' };
}
