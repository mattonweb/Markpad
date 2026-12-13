import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { PropertiesBlock } from './propertyBlock';
import type { ListPlace } from './propertyEdits';
import { type TypedProperty, typeChange } from './propertyTypes';
import { contentHash, type PropertyFormat, type PropertyKind } from './propertyValues';

/** A range, as offsets from the block's start. */
type Range = readonly [number, number];

/** A note with one property in its front matter, before another that every change must keep. */
interface Note {
  readonly state: EditorState;
  readonly block: PropertiesBlock;
  readonly at: (text: string, from?: number) => Range;
  readonly name: Range;
}

/**
 * Makes a state holding a note whose front matter starts with some lines.
 * @param lines The property's lines, without the last newline.
 * @param format The front matter's language.
 * @returns The note.
 */
function note(lines: string, format: PropertyFormat = 'yaml'): Note {
  const fence = format === 'toml' ? '+++' : '---';
  const frontMatter = `${lines}\nnote: kept`;
  const doc = `${fence}\n${frontMatter}\n${fence}\n# Seed list\n`;
  const at = (text: string, from = 0): Range => {
    const index = doc.indexOf(text, from);
    expect(index).toBeGreaterThanOrEqual(0);
    return [index, index + text.length];
  };
  const content = [4, 4 + frontMatter.length] as const;
  const block: PropertiesBlock = { start: 0, format, content, hash: contentHash(frontMatter) };
  return { state: EditorState.create({ doc }), block, at, name: [4, 4 + lines.search(/[:= ]/)] };
}

/**
 * Describes a single value.
 * @param made The note.
 * @param kind Its type now.
 * @param written The value as written, found after the name; empty for a YAML property with no value.
 * @param shown The value as the row shows it.
 * @returns The property.
 */
function single(made: Note, kind: PropertyKind, written: string, shown = written): TypedProperty {
  const value: Range = written === '' ? [made.name[1] + 1, made.name[1] + 1] : made.at(written, made.name[1]);
  return { kind, name: made.name, value, text: shown, items: undefined, list: undefined };
}

/**
 * Describes a list.
 * @param made The note.
 * @param style How the list is written.
 * @param items Each item as written, and as the row shows it.
 * @returns The property.
 */
function list(made: Note, style: ListPlace['style'], items: readonly (readonly [string, string])[]): TypedProperty {
  const values = items.map(([written]) => made.at(written, made.name[1]));
  const place: ListPlace = {
    style,
    range: style === 'brackets' ? [made.at('[')[0], made.at(']')[1]] : undefined,
    insertAt: undefined,
    prefix: '  - ',
    items: values.map((value) => {
      const line = made.state.doc.lineAt(value[0]);
      return { value, entry: style === 'lines' ? ([line.from, line.to + 1] as const) : undefined };
    }),
  };
  const shown = items.map(([, text]) => text);
  return { kind: 'list', name: made.name, value: undefined, text: '', items: shown, list: place };
}

/**
 * Changes a property's type and gives the property's lines after it.
 * @param made The note.
 * @param property The property.
 * @param kind The type to change it to.
 * @returns The lines, or `undefined` when the change is not offered.
 */
function changed(made: Note, property: TypedProperty, kind: PropertyKind): string | undefined {
  const change = typeChange(made.state, made.block, property, kind);
  if (change === undefined) {
    return undefined;
  }

  const text = made.state.update({ changes: change }).state.doc.toString();
  return text.slice(4, text.indexOf('\nnote: kept'));
}

/**
 * Changes a single value's type.
 * @param lines The property's lines.
 * @param kind Its type now.
 * @param written The value as written.
 * @param shown The value as the row shows it.
 * @param to The type to change it to.
 * @param format The front matter's language.
 * @returns The lines after the change, or `undefined` when it is not offered.
 */
function singleTo(
  lines: string,
  kind: PropertyKind,
  written: string,
  shown: string,
  to: PropertyKind,
  format: PropertyFormat = 'yaml',
): string | undefined {
  const made = note(lines, format);
  return changed(made, single(made, kind, written, shown), to);
}

describe('typeChange between single values', () => {
  it('quotes a number, a checkbox or a date in YAML so it reads back as text, keeping a comment', () => {
    expect([
      singleTo('count: 12 # rows', 'number', '12', '12', 'text'),
      singleTo('draft: true', 'checkbox', 'true', 'true', 'text'),
      singleTo('sown: 2026-03-14', 'date', '2026-03-14', '2026-03-14', 'text'),
    ]).toEqual(['count: "12" # rows', 'draft: "true"', 'sown: "2026-03-14"']);
  });

  it('writes a TOML value as a string', () => {
    expect(singleTo('count = 12', 'number', '12', '12', 'text', 'toml')).toBe('count = "12"');
  });

  it('unquotes text that is a number, a date or true', () => {
    expect([
      singleTo('count: "12"', 'text', '"12"', '12', 'number'),
      singleTo('sown = "2026-03-14"', 'text', '"2026-03-14"', '2026-03-14', 'date', 'toml'),
      singleTo('draft: "True"', 'text', '"True"', 'True', 'checkbox'),
    ]).toEqual(['count: 12', 'sown = 2026-03-14', 'draft: true']);
  });

  it('writes a date and time from text, with seconds in TOML', () => {
    expect(singleTo('at = "2026-03-14T09:30"', 'text', '"2026-03-14T09:30"', '2026-03-14T09:30', 'datetime', 'toml'))
      .toBe('at = 2026-03-14T09:30:00');
  });

  it('does not offer a type the text cannot hold', () => {
    const made = note('count: lots');
    const property = single(made, 'text', 'lots');
    expect(['number', 'date', 'datetime', 'checkbox'].map((kind) => changed(made, property, kind as PropertyKind)))
      .toEqual([undefined, undefined, undefined, undefined]);
  });

  it('makes an empty value an unticked checkbox, but no number or date', () => {
    const made = note('summary:');
    const property = single(made, 'text', '');
    expect([changed(made, property, 'checkbox'), changed(made, property, 'number'), changed(made, property, 'date')])
      .toEqual(['summary: false', undefined, undefined]);
  });
});

describe('typeChange to a list', () => {
  it('makes a value a one-item list in its place, dashed in YAML and in brackets in TOML, keeping a comment', () => {
    expect([
      singleTo('crop: carrots # first', 'text', 'carrots', 'carrots', 'list'),
      singleTo('count: 12', 'number', '12', '12', 'list'),
      singleTo('crop = "carrots" # first', 'text', '"carrots"', 'carrots', 'list', 'toml'),
    ]).toEqual(['crop:\n  - carrots # first', 'count:\n  - "12"', 'crop = ["carrots"] # first']);
  });

  it('makes an empty value an empty list', () => {
    expect(singleTo('crops:', 'text', '', '', 'list')).toBe('crops: []');
  });
});

describe('typeChange from a list', () => {
  it('puts a dashed list\'s one item after the colon, with the comment on its line', () => {
    const made = note('crops: # sown in March\n  - carrots # early');
    const plain = note('crops:\n  - carrots # early');
    expect([
      changed(made, list(made, 'lines', [['carrots', 'carrots']]), 'text'),
      changed(plain, list(plain, 'lines', [['carrots', 'carrots']]), 'text'),
    ]).toEqual(['crops: carrots # sown in March', 'crops: carrots # early']);
  });

  it('puts a one-item list in brackets in its place, keeping a comment inside the brackets', () => {
    const toml = note('counts = [\n  "12", # rows\n] # beds', 'toml');
    expect(changed(toml, list(toml, 'brackets', [['"12"', '12']]), 'number')).toBe('counts = 12 # rows # beds');
  });

  it('makes an empty list an empty YAML value, or an empty TOML string', () => {
    const yaml = note('crops: []');
    const toml = note('crops = []', 'toml');
    expect([changed(yaml, list(yaml, 'brackets', []), 'text'), changed(toml, list(toml, 'brackets', []), 'text')])
      .toEqual(['crops:', 'crops = ""']);
  });

  it('does not offer a single value for a list of two, or one with an item only its source can show', () => {
    const two = note('crops: [carrots, beets]');
    const nested = note('crops: [[a]]');
    const unreadable: TypedProperty = { ...list(nested, 'brackets', []), items: undefined };
    expect([
      changed(two, list(two, 'brackets', [['carrots', 'carrots'], ['beets', 'beets']]), 'text'),
      changed(nested, unreadable, 'text'),
    ]).toEqual([undefined, undefined]);
  });
});

describe('typeChange when nothing changes', () => {
  it('offers neither the type a property has nor a change to a block that is out of date', () => {
    const made = note('count: 12');
    const property = single(made, 'number', '12');
    const later = made.state.update({ changes: { from: 0, insert: 'x' } }).state;
    expect([changed(made, property, 'number'), typeChange(later, made.block, property, 'text')]).toEqual([
      undefined,
      undefined,
    ]);
  });
});
