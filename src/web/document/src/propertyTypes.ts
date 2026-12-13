// Changes a property's type from its menu in Live Preview (docs/SDD.md section 12.30, step D). Markpad keeps no types
// of its own (Obsidian's `.obsidian/types.json` is not read), so a type is changed by rewriting the value until the
// file itself says the new type, as Matt decided: `12` becomes `"12"` for text, a value becomes a one-item list. A
// type the value cannot hold, such as a number from `abc`, or a single value from a list of two, is not offered.
// Every function here is pure, so the menu that calls them stays thin.
import type { ChangeSpec, EditorState } from '@codemirror/state';
import { isCurrent, type PropertiesBlock } from './propertyBlock';
import { type ListPlace, valueChange } from './propertyEdits';
import { type PropertyFormat, type PropertyKind, tomlString, writeValue, yamlText } from './propertyValues';

/** A range, as offsets from the block's start. */
type Range = readonly [number, number];

/** A property as its row shows it, with where it is written. */
export interface TypedProperty {
  /** Its type now. */
  readonly kind: PropertyKind;

  /** Its name, with its quotes. */
  readonly name: Range;

  /** Its single value, when it can be edited as one; empty for a YAML property with no value. */
  readonly value: Range | undefined;

  /** Its single value as the row shows it, empty for none: `true` or `false` for a checkbox. */
  readonly text: string;

  /** A list's items as the row shows them, or `undefined` when an item is only its source. */
  readonly items: readonly string[] | undefined;

  /** Where a list and its items are written, when the host placed it. */
  readonly list: ListPlace | undefined;
}

/** The types a property can be changed to, in the menu's order. */
export const propertyKinds: readonly PropertyKind[] = ['text', 'list', 'number', 'checkbox', 'date', 'datetime'];

/**
 * Gets the change that gives a property another type. Only the value is written again, so a comment after it, or on
 * the property's other lines, stays: a single value is written in its place, as the value box writes one; a value
 * becomes a list in its place, dashed on the next line in YAML; and a list's one item takes the list's place, or in a
 * dashed list goes after the colon while its line goes.
 * @param state The editor state.
 * @param block The block.
 * @param property The property.
 * @param kind The type to change it to.
 * @returns The change, or `undefined` when the property has that type already, its value cannot hold the new one, or
 * the block is out of date.
 */
export function typeChange(
  state: EditorState,
  block: PropertiesBlock,
  property: TypedProperty,
  kind: PropertyKind,
): ChangeSpec | undefined {
  if (kind === property.kind || !isCurrent(state, block)) {
    return undefined;
  }

  if (property.kind === 'list') {
    return fromList(state, block, property, kind);
  }

  const value = property.value;
  if (value === undefined) {
    return undefined;
  }

  if (kind === 'list') {
    return toList(state, block, property.name, value, property.text.trim());
  }

  const written = singleValue(property.text, kind, block.format);
  return written === undefined ? undefined : valueChange(state, block, value, written);
}

/**
 * Gets the change that makes a list of one item or none a single value.
 * @param state The editor state.
 * @param block The block.
 * @param property The property, a list.
 * @param kind The type to change it to.
 * @returns The change, or `undefined` when the list has more than one item or one only its source can show.
 */
function fromList(
  state: EditorState,
  block: PropertiesBlock,
  property: TypedProperty,
  kind: PropertyKind,
): ChangeSpec | undefined {
  const list = property.list;
  const items = property.items ?? ['', ''];
  const written = items.length > 1 ? undefined : singleValue(items[0] ?? '', kind, block.format);
  if (list === undefined || written === undefined) {
    return undefined;
  }

  if (list.style === 'brackets') {
    const range = list.range;
    const comments = bracketComments(state, block, list);
    return range === undefined ? undefined : valueChange(state, block, range, written + comments);
  }

  const item = list.items[0];
  const colon = colonAfter(state, block, property.name);
  if (item?.entry === undefined || item.value === undefined || colon === undefined) {
    return undefined;
  }

  const keyTail = state.sliceDoc(colon + 1, state.doc.lineAt(colon).to);
  const itemTail = state.sliceDoc(block.start + item.value[1], block.start + item.entry[1]).trim();
  const comment = itemTail.startsWith('#') && keyTail.trim() === '' ? ` ${itemTail}` : '';
  const value = written === '' ? '' : ` ${written}`;
  return [
    { from: colon + 1, insert: value + comment },
    { from: block.start + item.entry[0], to: block.start + item.entry[1], insert: '' },
  ];
}

/**
 * Gets the change that makes a single value a list of it, or an empty list for none.
 * @param state The editor state.
 * @param block The block.
 * @param name The property's name.
 * @param value The value's range.
 * @param text The value as the row shows it, trimmed.
 * @returns The change, or `undefined` when the YAML key's colon cannot be found.
 */
function toList(
  state: EditorState,
  block: PropertiesBlock,
  name: Range,
  value: Range,
  text: string,
): ChangeSpec | undefined {
  if (block.format === 'toml') {
    return valueChange(state, block, value, `[${text === '' ? '' : tomlString(text)}]`);
  }

  const colon = colonAfter(state, block, name);
  if (text === '' || colon === undefined) {
    return text === '' ? valueChange(state, block, value, '[]') : undefined;
  }

  return { from: colon + 1, to: block.start + value[1], insert: `\n  - ${yamlText(text)}` };
}

/**
 * Gets the comments inside a list's brackets, which a list's one item keeps when it takes the list's place. What lies
 * outside the items is commas, spaces and comments, so a `#` there starts a comment.
 * @param state The editor state.
 * @param block The block.
 * @param list The list, in brackets.
 * @returns The comments, each after a space, or nothing.
 */
function bracketComments(state: EditorState, block: PropertiesBlock, list: ListPlace): string {
  const range = list.range ?? [0, 0];
  let text = state.sliceDoc(block.start + range[0], block.start + range[1]);
  for (const item of list.items) {
    const value = item.value ?? [0, 0];
    text = text.slice(0, value[0] - range[0]) + ' '.repeat(value[1] - value[0]) + text.slice(value[1] - range[0]);
  }

  return (text.match(/#[^\n]*/g) ?? []).map((comment) => ` ${comment.trim()}`).join('');
}

/**
 * Finds the colon after a YAML key, on the key's line.
 * @param state The editor state.
 * @param block The block.
 * @param name The key's range.
 * @returns The colon's offset in the editor's text, or `undefined` when there is none.
 */
function colonAfter(state: EditorState, block: PropertiesBlock, name: Range): number | undefined {
  const from = block.start + name[1];
  const at = state.sliceDoc(from, state.doc.lineAt(from).to).indexOf(':');
  return at === -1 ? undefined : from + at;
}

/**
 * Writes a single value as a type, so it reads back as that type.
 * @param text The value as the row shows it, empty for none.
 * @param kind The type, not a list.
 * @param format The front matter's language.
 * @returns The value, empty for none in YAML, or `undefined` when the value cannot be one of that type. An empty value
 * is no number or date, since it would still read as empty text.
 */
function singleValue(text: string, kind: PropertyKind, format: PropertyFormat): string | undefined {
  const trimmed = text.trim();
  if (kind === 'checkbox') {
    return checkboxValue(trimmed.toLowerCase());
  }

  if (kind === 'text') {
    return writeValue(text, 'text', format);
  }

  return trimmed === '' ? undefined : writeValue(trimmed, kind, format);
}

/**
 * Writes a value as a checkbox: `true` or `false` as written in any case, and `false` for none.
 * @param lower The value, trimmed and in lower case.
 * @returns The checkbox's value, or `undefined` for any other text.
 */
function checkboxValue(lower: string): string | undefined {
  if (lower === '') {
    return 'false';
  }

  return lower === 'true' || lower === 'false' ? lower : undefined;
}
