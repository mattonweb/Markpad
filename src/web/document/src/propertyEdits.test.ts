import { type ChangeSpec, EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { PropertiesBlock } from './propertyBlock';
import {
  addItemChange,
  addPropertyChange,
  type ListPlace,
  propertyKey,
  removeItemChange,
  removePropertyChange,
  renameChange,
} from './propertyEdits';
import { contentHash, type PropertyFormat } from './propertyValues';

/** A note's state, the block drawn from it, and a way to find text in it. */
interface Note {
  readonly state: EditorState;
  readonly block: PropertiesBlock;
  readonly at: (text: string, from?: number) => readonly [number, number];
}

/**
 * Makes a state holding a note whose front matter is in its fences, as a block drawn from it describes it.
 * @param frontMatter The front matter's text between its fences.
 * @param format The front matter's language.
 * @returns The note.
 */
function note(frontMatter: string, format: PropertyFormat = 'yaml'): Note {
  const fence = format === 'toml' ? '+++' : '---';
  const doc = `${fence}\n${frontMatter}\n${fence}\n# Seed list\n`;
  const content = [4, 4 + frontMatter.length] as const;
  const block: PropertiesBlock = { start: 0, format, content, hash: contentHash(frontMatter) };
  const at = (text: string, from = 0): readonly [number, number] => {
    const index = doc.indexOf(text, from);
    expect(index).toBeGreaterThanOrEqual(0);
    return [index, index + text.length];
  };
  return { state: EditorState.create({ doc }), block, at };
}

/**
 * Applies a change to a state's text.
 * @param state The state.
 * @param change The change, which must be there.
 * @returns The front matter's text after it, between its fences.
 */
function applied(state: EditorState, change: ChangeSpec | undefined): string {
  expect(change).toBeDefined();
  const text = state.update(change === undefined ? {} : { changes: change }).state.doc.toString();
  return text.slice(4, text.indexOf('\n# Seed list') - 4);
}

/**
 * Describes a list in brackets.
 * @param range The brackets and what is between them.
 * @param values Each item's text.
 * @returns The list.
 */
function brackets(
  range: readonly [number, number],
  values: readonly (readonly [number, number] | undefined)[],
): ListPlace {
  return {
    style: 'brackets',
    range,
    insertAt: undefined,
    prefix: '',
    items: values.map((value) => ({ value, entry: undefined })),
  };
}

describe('a list of lines', () => {
  const { state, block, at } = note('tags:\n  - carrots\n  - beets\ndraft: true');
  const list: ListPlace = {
    style: 'lines',
    range: undefined,
    insertAt: at('draft')[0],
    prefix: '  - ',
    items: [
      { value: at('carrots'), entry: at('  - carrots\n') },
      { value: at('beets'), entry: at('  - beets\n') },
    ],
  };

  it('loses an item with its line', () => {
    expect(applied(state, removeItemChange(state, block, list, 0))).toBe('tags:\n  - beets\ndraft: true');
  });

  it('takes a new item on a line after the last, quoted when YAML would read it as another type', () => {
    expect(applied(state, addItemChange(state, block, list, ' 12 '))).toBe(
      'tags:\n  - carrots\n  - beets\n  - "12"\ndraft: true',
    );
  });

  it('takes no empty item', () => {
    expect(addItemChange(state, block, list, '  ')).toBeUndefined();
  });

  it('changes nothing once the front matter has changed since the block was drawn', () => {
    const changed = state.update({ changes: { from: at('beets')[0], insert: 'red ' } }).state;
    expect([removeItemChange(changed, block, list, 0), addItemChange(changed, block, list, 'leeks')]).toEqual([
      undefined,
      undefined,
    ]);
  });
});

describe('a list in brackets', () => {
  it('is written again without the item removed', () => {
    const { state, block, at } = note('tags: [vegetables, "raised-beds", 12]');
    const list = brackets(at('[vegetables, "raised-beds", 12]'), [at('vegetables'), at('"raised-beds"'), at('12')]);
    expect(applied(state, removeItemChange(state, block, list, 1))).toBe('tags: [vegetables, 12]');
  });

  it('loses the last item with the comma before it, and keeps comments after the brackets', () => {
    const { state, block, at } = note('tags: [vegetables, herbs] # beds');
    const list = brackets(at('[vegetables, herbs]'), [at('vegetables'), at('herbs')]);
    expect(applied(state, removeItemChange(state, block, list, 1))).toBe('tags: [vegetables] # beds');
  });

  it('loses an item on a line of its own with its line and comment, keeping the other lines as written', () => {
    const { state, block, at } = note('rows = [\n  "carrots", # early\n  "beets", # late\n]', 'toml');
    const list = brackets(at('[\n  "carrots", # early\n  "beets", # late\n]'), [at('"carrots"'), at('"beets"')]);
    expect([
      applied(state, removeItemChange(state, block, list, 0)),
      applied(state, removeItemChange(state, block, list, 1)),
    ]).toEqual(['rows = [\n  "beets", # late\n]', 'rows = [\n  "carrots", # early\n]']);
  });

  it('takes a new item on a line of its own after the last, as the list writes its lines', () => {
    const trailing = note('rows = [\n  "carrots", # early\n]', 'toml');
    const bare = note('rows = [\n  "carrots" # early\n]', 'toml');
    const added = (made: typeof trailing): string =>
      applied(
        made.state,
        addItemChange(made.state, made.block, brackets(made.at('['), [made.at('"carrots"')]), 'beets'),
      );
    expect([added(trailing), added(bare)]).toEqual([
      'rows = [\n  "carrots", # early\n  "beets",\n]',
      'rows = [\n  "carrots", # early\n  "beets"\n]',
    ]);
  });

  it('takes a new YAML item quoted when it holds a comma, as a TOML string, and into an empty list', () => {
    const added = (frontMatter: string, format: PropertyFormat, item: string, text: string): string => {
      const { state, block, at } = note(frontMatter, format);
      const list = brackets(at(frontMatter.slice(frontMatter.indexOf('['))), item === '' ? [] : [at(item)]);
      return applied(state, addItemChange(state, block, list, text));
    };
    expect([
      added('tags: [vegetables]', 'yaml', 'vegetables', 'herbs, dried'),
      added('tags = ["vegetables"]', 'toml', '"vegetables"', 'herbs'),
      added('tags: []', 'yaml', '', 'herbs'),
    ]).toEqual(['tags: [vegetables, "herbs, dried"]', 'tags = ["vegetables", "herbs"]', 'tags: [herbs]']);
  });

  it('is not written again when an item is only its source, such as a nested list', () => {
    const { state, block, at } = note('tags: [vegetables, [a, b]]');
    const list = brackets(at('[vegetables, [a, b]]'), [at('vegetables'), undefined]);
    expect([removeItemChange(state, block, list, 0), addItemChange(state, block, list, 'herbs')]).toEqual([
      undefined,
      undefined,
    ]);
  });
});

describe('renameChange', () => {
  it('writes a YAML name in place, quoted when YAML would read it as another type', () => {
    const { state, block, at } = note('title: Spring planting\ndraft: true');
    expect(applied(state, renameChange(state, block, at('title'), ' heading ', ['title', 'draft']))).toBe(
      'heading: Spring planting\ndraft: true',
    );
    expect(applied(state, renameChange(state, block, at('title'), 'yes', ['title', 'draft']))).toBe(
      '"yes": Spring planting\ndraft: true',
    );
  });

  it('writes a TOML name bare when it can be, and quoted otherwise', () => {
    const { state, block, at } = note('title = "Spring planting"', 'toml');
    expect([
      applied(state, renameChange(state, block, at('title'), 'sub-title_2', ['title'])),
      applied(state, renameChange(state, block, at('title'), 'sub title', ['title'])),
    ]).toEqual(['sub-title_2 = "Spring planting"', '"sub title" = "Spring planting"']);
  });

  it('refuses an empty name and one another property has', () => {
    const { state, block, at } = note('title: Spring planting\ndraft: true');
    expect([
      renameChange(state, block, at('title'), ' ', ['title', 'draft']),
      renameChange(state, block, at('title'), 'draft', ['title', 'draft']),
    ]).toEqual([undefined, undefined]);
  });
});

describe('addPropertyChange', () => {
  it('adds a YAML property with no value on the line where a new one goes', () => {
    const { state, block } = note('title: Spring planting');
    expect(applied(state, addPropertyChange(state, block, 27, 'summary', ['title']))).toBe(
      'title: Spring planting\nsummary:',
    );
  });

  it('adds a TOML property as an empty string, before a table', () => {
    const { state, block, at } = note('title = "Spring planting"\n\n[owner]\nname = "Sample Gardener"', 'toml');
    const insertAt = at('\n[owner]')[0] + 1;
    expect(applied(state, addPropertyChange(state, block, insertAt, 'summary', ['title', 'owner']))).toBe(
      'title = "Spring planting"\n\nsummary = ""\n[owner]\nname = "Sample Gardener"',
    );
  });

  it('refuses a name another property has', () => {
    const { state, block } = note('title: Spring planting');
    expect(addPropertyChange(state, block, 27, 'title', ['title'])).toBeUndefined();
  });
});

describe('removePropertyChange', () => {
  it('removes a property with all of its lines', () => {
    const { state, block, at } = note('title: Spring planting\ntags:\n  - carrots\ndraft: true');
    expect(applied(state, removePropertyChange(state, block, at('tags:\n  - carrots\n')))).toBe(
      'title: Spring planting\ndraft: true',
    );
  });

  it('removes nothing once the front matter has changed since the block was drawn', () => {
    const { state, block, at } = note('title: Spring planting');
    const changed = state.update({ changes: { from: 0, insert: 'x' } }).state;
    expect(removePropertyChange(changed, block, at('title: Spring planting\n'))).toBeUndefined();
  });
});

describe('propertyKey', () => {
  it.each([
    ['title', 'yaml', 'title'],
    ['2026', 'yaml', '"2026"'],
    ['sown-on', 'toml', 'sown-on'],
    ['sown on', 'toml', '"sown on"'],
  ] as const)('writes %j as a %s key %s', (name, format, key) => {
    expect(propertyKey(name, format)).toBe(key);
  });
});
