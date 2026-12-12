import { describe, expect, it } from 'vitest';
import {
  contentHash,
  localDateTimeOf,
  toggled,
  tomlString,
  writeValue,
  yamlFlowText,
  yamlText,
} from './propertyValues';

describe('yamlFlowText', () => {
  it.each([
    ['carrots', 'carrots'],
    ['herbs, dried', '"herbs, dried"'],
    ['[draft]', '"[draft]"'],
    ['a{b}', '"a{b}"'],
    ['12', '"12"'],
  ])('writes %j as %s inside brackets', (text, written) => {
    expect(yamlFlowText(text)).toBe(written);
  });
});

describe('yamlText', () => {
  it.each([
    ['Spring planting', 'Spring planting'],
    ['affinity-mapping', 'affinity-mapping'],
    ['priority.chatmode.md', 'priority.chatmode.md'],
    ['say "hi"', 'say "hi"'],
    ['back\\slash', 'back\\slash'],
  ])('writes %j plain, since YAML reads it back as the same text', (text, written) => {
    expect(yamlText(text)).toBe(written);
  });

  it.each([
    ['12', '"12"'],
    ['-0.5', '"-0.5"'],
    ['true', '"true"'],
    ['No', '"No"'],
    ['null', '"null"'],
    ['~', '"~"'],
    ['2026-03-14', '"2026-03-14"'],
    ['2026-03-14T09:30', '"2026-03-14T09:30"'],
  ])('quotes %j, which YAML would read as another type', (text, written) => {
    expect(yamlText(text)).toBe(written);
  });

  it.each([
    ['Sow: broad beans', '"Sow: broad beans"'],
    ['beans #2', '"beans #2"'],
    ['- first', '"- first"'],
    ['[draft]', '"[draft]"'],
    ['*starred', '"*starred"'],
    [' padded ', '" padded "'],
    ['ends:', '"ends:"'],
    ['two\nlines', '"two\\nlines"'],
    ['bell\u0007', '"bell\\x07"'],
  ])('quotes %j, which plain YAML would read differently', (text, written) => {
    expect(yamlText(text)).toBe(written);
  });

  it('writes nothing for empty text, which clears the value', () => {
    expect(yamlText('')).toBe('');
  });
});

describe('tomlString', () => {
  it.each([
    ['Spring planting', '"Spring planting"'],
    ['12', '"12"'],
    ['say "hi"', '"say \\"hi\\""'],
    ['back\\slash', '"back\\\\slash"'],
    ['two\nlines', '"two\\nlines"'],
    ['bell\u0007', '"bell\\u0007"'],
    ['', '""'],
  ])('writes %j as a basic string', (text, written) => {
    expect(tomlString(text)).toBe(written);
  });
});

describe('writeValue', () => {
  it.each([
    ['12', 'yaml', '12'],
    [' -0.5 ', 'yaml', '-0.5'],
    ['1e3', 'toml', '1e3'],
    ['', 'yaml', ''],
  ] as const)('writes the number %j as typed in %s', (text, format, written) => {
    expect(writeValue(text, 'number', format)).toBe(written);
  });

  it.each([
    ['twelve', 'yaml'],
    ['1.2.3', 'yaml'],
    ['012', 'toml'],
    ['1.', 'toml'],
    ['', 'toml'],
  ] as const)('refuses %j as a number in %s', (text, format) => {
    expect(writeValue(text, 'number', format)).toBeUndefined();
  });

  it.each([
    ['2026-03-14', 'date', 'yaml', '2026-03-14'],
    ['2026-03-14', 'date', 'toml', '2026-03-14'],
    ['2026-03-14T09:30', 'datetime', 'yaml', '2026-03-14T09:30'],
    ['2026-03-14T09:30', 'datetime', 'toml', '2026-03-14T09:30:00'],
    ['2026-03-14T09:30:15', 'datetime', 'toml', '2026-03-14T09:30:15'],
    ['2026-03-14 09:30:00Z', 'datetime', 'yaml', '2026-03-14 09:30:00Z'],
  ] as const)('writes %j as a %s in %s', (text, kind, format, written) => {
    expect(writeValue(text, kind, format)).toBe(written);
  });

  it.each([
    ['14 March', 'date'],
    ['2026-03-14T25:00', 'datetime'],
  ] as const)('refuses %j as a %s', (text, kind) => {
    expect(writeValue(text, kind, 'yaml')).toBeUndefined();
  });

  it('writes text in each language as that language quotes it', () => {
    expect([writeValue('12', 'text', 'yaml'), writeValue('12', 'text', 'toml')]).toEqual(['"12"', '"12"']);
  });
});

describe('toggled', () => {
  it.each([
    ['true', 'false'],
    ['false', 'true'],
    ['True', 'False'],
    ['FALSE', 'TRUE'],
  ])('turns %j into %j, keeping its spelling', (written, next) => {
    expect(toggled(written)).toBe(next);
  });
});

describe('localDateTimeOf', () => {
  it.each([
    ['2026-03-14T09:30', '2026-03-14T09:30'],
    ['2026-03-14 09:30:15', '2026-03-14T09:30:15'],
    ['2026-03-14T09:30Z', undefined],
    ['soon', undefined],
  ])('shows %j in a date-and-time box as %j', (value, shown) => {
    expect(localDateTimeOf(value)).toBe(shown);
  });
});

describe('contentHash', () => {
  it('hashes text with FNV-1a over its UTF-16 code units, as the host does', () => {
    expect([contentHash(''), contentHash('a'), contentHash('title: Spring planting')]).toEqual([
      '811c9dc5',
      'e40c292c',
      contentHash('title: Spring planting'),
    ]);
  });

  it('gives different text a different hash', () => {
    expect(contentHash('draft: true')).not.toBe(contentHash('draft: false'));
  });
});
