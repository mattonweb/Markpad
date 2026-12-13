// Changes a property's type from its menu in Live Preview (docs/SDD.md section 12.30, step D). Markpad keeps no types
// of its own (Obsidian's `.obsidian/types.json` is not read), so a type is changed by rewriting the value until the
// file itself says the new type, as Matt decided: `12` becomes `"12"` for text, a value becomes a one-item list. A
// type the value cannot hold, such as a number from `abc`, or a single value from a list of two, is not offered.
// Every function here is pure, so the menu that calls them stays thin.
import type { ChangeSpec, EditorState } from '@codemirror/state';
import { isCurrent, type PropertiesBlock } from './propertyBlock';
import { valueChange } from './propertyEdits';
import { type PropertyFormat, type PropertyKind, tomlString, writeValue, yamlText } from './propertyValues';

/** A range, as offsets from the block's start. */
type Range = readonly [number, number];

/** A property as its row shows it, with where it is written. */
export interface TypedProperty {
  /** Its type now. */
  readonly kind: PropertyKind;

  /** Its name, with its quotes. */
  readonly name: Range;

  /** Its whole lines, with their newline. */
  readonly entry: Range;

  /** Its single value, when it can be edited as one; empty for a YAML property with no value. */
  readonly value: Range | undefined;

  /** Its single value as the row shows it, empty for none: `true` or `false` for a checkbox. */
  readonly text: string;

  /** A list's items as the row shows them, or `undefined` when an item is only its source. */
  readonly items: readonly string[] | undefined;
}

/** The types a property can be changed to, in the menu's order. */
export const propertyKinds: readonly PropertyKind[] = ['text', 'list', 'number', 'checkbox', 'date', 'datetime'];

/**
 * Gets the change that gives a property another type. A single value changed to another single value is written in
 * its place, as the value box writes one; a change to or from a list writes the property's lines again, which drops
 * a comment on them.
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

  const head = state.sliceDoc(block.start + property.entry[0], block.start + property.name[1]);
  if (property.kind === 'list') {
    const items = property.items ?? ['', ''];
    const written = items.length > 1 ? undefined : singleValue(items[0] ?? '', kind, block.format);
    return written === undefined ? undefined : entryChange(block, property, head + assignment(written, block.format));
  }

  if (property.value === undefined) {
    return undefined;
  }

  if (kind === 'list') {
    return entryChange(block, property, head + listOf(property.text, block.format));
  }

  const written = singleValue(property.text, kind, block.format);
  return written === undefined ? undefined : valueChange(state, block, property.value, written);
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

/**
 * Writes what follows a property's name for a single value: `: value` or `:` in YAML, and ` = value` in TOML.
 * @param written The value as written, empty for none.
 * @param format The front matter's language.
 * @returns The text, with its newline.
 */
function assignment(written: string, format: PropertyFormat): string {
  if (format === 'toml') {
    return ` = ${written}\n`;
  }

  return written === '' ? ':\n' : `: ${written}\n`;
}

/**
 * Writes what follows a property's name for a list of its one value, or an empty list for none: in YAML a dashed
 * line, and in TOML brackets. Items are text.
 * @param text The value as the row shows it, empty for none.
 * @param format The front matter's language.
 * @returns The text, with its newline.
 */
function listOf(text: string, format: PropertyFormat): string {
  const trimmed = text.trim();
  if (format === 'toml') {
    return ` = [${trimmed === '' ? '' : tomlString(trimmed)}]\n`;
  }

  return trimmed === '' ? ': []\n' : `:\n  - ${yamlText(trimmed)}\n`;
}

/**
 * Gets the change that writes a property's lines again.
 * @param block The block.
 * @param property The property.
 * @param lines The new lines.
 * @returns The change.
 */
function entryChange(block: PropertiesBlock, property: TypedProperty, lines: string): ChangeSpec {
  return { from: block.start + property.entry[0], to: block.start + property.entry[1], insert: lines };
}
