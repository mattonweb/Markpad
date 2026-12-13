import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { valueChange } from './propertyEdits';
import { isCurrent, type PropertiesBlock, rangeOf } from './propertyBlock';
import { contentHash } from './propertyValues';

/**
 * Makes a state holding a note whose front matter starts after some text, as a block drawn from it describes it.
 * @param frontMatter The front matter's text between its fences.
 * @param before Text before the block, which moves it along.
 * @returns The state and the block.
 */
function note(frontMatter: string, before = ''): { state: EditorState; block: PropertiesBlock } {
  const doc = `${before}---\n${frontMatter}\n---\n# Seed list\n`;
  const block: PropertiesBlock = {
    start: before.length,
    format: 'yaml',
    content: [4, 4 + frontMatter.length],
    hash: contentHash(frontMatter),
  };
  return { state: EditorState.create({ doc }), block };
}

/**
 * Applies a change to a state's text.
 * @param state The state.
 * @param change The change, which must be there.
 * @returns The text after it.
 */
function applied(state: EditorState, change: ReturnType<typeof valueChange>): string {
  expect(change).toBeDefined();
  return state.update(change === undefined ? {} : { changes: change }).state.doc.toString();
}

describe('rangeOf', () => {
  it('reads a range written from,to', () => {
    expect(rangeOf('11,26')).toEqual([11, 26]);
  });

  it.each([undefined, '', '11', '11,', 'a,b'])('reads no range from %j', (attribute) => {
    expect(rangeOf(attribute)).toBeUndefined();
  });
});

describe('isCurrent', () => {
  it('holds while the front matter has the text the block was drawn from, wherever the block now is', () => {
    const { state, block } = note('title: Spring planting');
    const moved = state.update({ changes: { from: 0, insert: 'x' } }).state;
    expect([isCurrent(state, block), isCurrent(moved, { ...block, start: 1 })]).toEqual([true, true]);
  });

  it('fails once the front matter has changed since the block was drawn', () => {
    const { state, block } = note('title: Spring planting');
    const changed = state.update({ changes: { from: 11, to: 17, insert: 'Autumn' } }).state;
    expect(isCurrent(changed, block)).toBe(false);
  });
});

describe('valueChange', () => {
  it('writes a value in place of the old one, and only there', () => {
    const { state, block } = note('title: Spring planting\ndraft: true', 'Intro\n');
    expect(applied(state, valueChange(state, block, [11, 26], 'Autumn sowing'))).toBe(
      'Intro\n---\ntitle: Autumn sowing\ndraft: true\n---\n# Seed list\n',
    );
  });

  it('puts a space before a value written where a YAML property had none', () => {
    const { state, block } = note('summary:\ndraft: true');
    expect(applied(state, valueChange(state, block, [12, 12], 'Broad beans'))).toBe(
      '---\nsummary: Broad beans\ndraft: true\n---\n# Seed list\n',
    );
  });

  it('clears a YAML value with the spaces before it, leaving the key and its colon', () => {
    const { state, block } = note('title: Spring planting\ndraft: true');
    expect(applied(state, valueChange(state, block, [11, 26], ''))).toBe(
      '---\ntitle:\ndraft: true\n---\n# Seed list\n',
    );
  });

  it('changes nothing when an empty value stays empty', () => {
    const { state, block } = note('summary:');
    expect(valueChange(state, block, [12, 12], '')).toBeUndefined();
  });

  it('writes nothing once the front matter has changed since the block was drawn', () => {
    const { state, block } = note('title: Spring planting');
    const changed = state.update({ changes: { from: 11, to: 17, insert: 'Autumn' } }).state;
    expect(valueChange(changed, block, [11, 26], 'Winter')).toBeUndefined();
  });
});
