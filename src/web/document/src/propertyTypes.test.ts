import { type ChangeSpec, EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { PropertiesBlock } from './propertyBlock';
import { type TypedProperty, typeChange } from './propertyTypes';
import { contentHash, type PropertyFormat, type PropertyKind } from './propertyValues';

/** A range, as offsets from the block's start. */
type Range = readonly [number, number];

/**
 * Makes a state holding a note with one property in its front matter, and the property as its row shows it.
 * @param line The property's lines, without the last newline.
 * @param kind Its type now.
 * @param shown Its value as the row shows it, or its items for a list.
 * @param format The front matter's language.
 * @param value Its value as written, when it is a single value; found in the line after the name.
 * @returns The state, the block and the property.
 */
function note(
  line: string,
  kind: PropertyKind,
  shown: string | readonly string[] | undefined,
  format: PropertyFormat = 'yaml',
  value?: string,
): { state: EditorState; block: PropertiesBlock; property: TypedProperty } {
  const fence = format === 'toml' ? '+++' : '---';
  const frontMatter = `${line}\nnote: kept`;
  const doc = `${fence}\n${frontMatter}\n${fence}\n# Seed list\n`;
  const nameEnd = 4 + line.search(/[:= ]/);
  const valueAt = value === undefined ? -1 : doc.indexOf(value, nameEnd + 1);
  const valueRange: Range | undefined =
    value === undefined ? undefined : value === '' ? [nameEnd + 1, nameEnd + 1] : [valueAt, valueAt + value.length];
  const property: TypedProperty = {
    kind,
    name: [4, nameEnd],
    entry: [4, 5 + line.length],
    value: valueRange,
    text: typeof shown === 'string' ? shown : '',
    items: typeof shown === 'string' ? undefined : shown,
  };
  const block: PropertiesBlock = {
    start: 0,
    format,
    content: [4, 4 + frontMatter.length],
    hash: contentHash(frontMatter),
  };
  return { state: EditorState.create({ doc }), block, property };
}

/**
 * Changes a property's type and gives the property's lines after it.
 * @param made The note.
 * @param made.state The state.
 * @param made.block The block.
 * @param made.property The property.
 * @param kind The type to change it to.
 * @returns The property's lines, or `undefined` when the change is not offered.
 */
function changed(
  made: { state: EditorState; block: PropertiesBlock; property: TypedProperty },
  kind: PropertyKind,
): string | undefined {
  const change: ChangeSpec | undefined = typeChange(made.state, made.block, made.property, kind);
  if (change === undefined) {
    return undefined;
  }

  const text = made.state.update({ changes: change }).state.doc.toString();
  return text.slice(4, text.indexOf('\nnote: kept'));
}

describe('typeChange to and from text', () => {
  it('quotes a number, a checkbox or a date in YAML so it reads back as text', () => {
    expect([
      changed(note('count: 12', 'number', '12', 'yaml', '12'), 'text'),
      changed(note('draft: true', 'checkbox', 'true', 'yaml', 'true'), 'text'),
      changed(note('sown: 2026-03-14', 'date', '2026-03-14', 'yaml', '2026-03-14'), 'text'),
    ]).toEqual(['count: "12"', 'draft: "true"', 'sown: "2026-03-14"']);
  });

  it('writes a TOML value as a string', () => {
    expect(changed(note('count = 12', 'number', '12', 'toml', '12'), 'text')).toBe('count = "12"');
  });

  it('unquotes text that is a number, a date or true', () => {
    expect([
      changed(note('count: "12"', 'text', '12', 'yaml', '"12"'), 'number'),
      changed(note('sown = "2026-03-14"', 'text', '2026-03-14', 'toml', '"2026-03-14"'), 'date'),
      changed(note('draft: "True"', 'text', 'True', 'yaml', '"True"'), 'checkbox'),
    ]).toEqual(['count: 12', 'sown = 2026-03-14', 'draft: true']);
  });

  it('writes a date and time from text, with seconds in TOML', () => {
    const shown = '2026-03-14T09:30';
    expect(changed(note(`at = "${shown}"`, 'text', shown, 'toml', `"${shown}"`), 'datetime')).toBe(
      'at = 2026-03-14T09:30:00',
    );
  });

  it('does not offer a type the text cannot hold', () => {
    const text = note('count: lots', 'text', 'lots', 'yaml', 'lots');
    expect([changed(text, 'number'), changed(text, 'date'), changed(text, 'datetime'), changed(text, 'checkbox')])
      .toEqual([undefined, undefined, undefined, undefined]);
  });

  it('makes an empty value an unticked checkbox, but no number or date', () => {
    const empty = note('summary:', 'text', '', 'yaml', '');
    expect([changed(empty, 'checkbox'), changed(empty, 'number'), changed(empty, 'date')]).toEqual([
      'summary: false',
      undefined,
      undefined,
    ]);
  });
});

describe('typeChange to and from a list', () => {
  it('makes a value a one-item list, dashed in YAML and in brackets in TOML', () => {
    expect([
      changed(note('crop: carrots', 'text', 'carrots', 'yaml', 'carrots'), 'list'),
      changed(note('count: 12', 'number', '12', 'yaml', '12'), 'list'),
      changed(note('crop = "carrots"', 'text', 'carrots', 'toml', '"carrots"'), 'list'),
    ]).toEqual(['crop:\n  - carrots', 'count:\n  - "12"', 'crop = ["carrots"]']);
  });

  it('makes an empty value an empty list', () => {
    expect(changed(note('crops:', 'text', '', 'yaml', ''), 'list')).toBe('crops: []');
  });

  it('makes a one-item list its value, as the type writes it', () => {
    expect([
      changed(note('crops:\n  - carrots', 'list', ['carrots']), 'text'),
      changed(note('counts = ["12"]', 'list', ['12'], 'toml'), 'number'),
      changed(note('crops: []', 'list', []), 'text'),
      changed(note('crops = []', 'list', [], 'toml'), 'text'),
    ]).toEqual(['crops: carrots', 'counts = 12', 'crops:', 'crops = ""']);
  });

  it('does not offer a single value for a list of two, or one with an item only its source can show', () => {
    expect([
      changed(note('crops: [carrots, beets]', 'list', ['carrots', 'beets']), 'text'),
      changed(note('crops: [[a]]', 'list', undefined), 'text'),
    ]).toEqual([undefined, undefined]);
  });
});

describe('typeChange when nothing changes', () => {
  it('offers neither the type a property has nor a change to a block that is out of date', () => {
    const made = note('count: 12', 'number', '12', 'yaml', '12');
    const later = made.state.update({ changes: { from: 0, insert: 'x' } }).state;
    expect([changed(made, 'number'), typeChange(later, made.block, made.property, 'text')]).toEqual([
      undefined,
      undefined,
    ]);
  });
});
