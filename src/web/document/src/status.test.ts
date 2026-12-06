import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { countWords, textStatus } from './status';

describe('countWords', () => {
  it('counts words and not the Markdown around them', () => {
    expect(countWords('# Seed plan\n\n- **Runner** beans, *then* peas.\n> Sow 2 rows')).toBe(9);
  });

  it('keeps a word with an apostrophe or a hyphen whole', () => {
    expect(countWords("Don't sow well-known seeds - yet")).toBe(5);
  });

  it('counts each CJK character as a word, even after other letters', () => {
    expect(countWords('beans日本語')).toBe(4);
  });

  it('counts nothing in an empty text', () => {
    expect(countWords('  \n')).toBe(0);
  });
});

describe('textStatus', () => {
  it('gives the cursor line and column from 1, with no selection', () => {
    const state = EditorState.create({ doc: '# Beds\nSow the beans', selection: { anchor: 11 } });
    expect(textStatus(state)).toEqual({ line: 2, column: 5, words: 4, selectedWords: null });
  });

  it('counts the words in the selection', () => {
    const state = EditorState.create({ doc: 'Sow the runner beans', selection: { anchor: 4, head: 14 } });
    expect(textStatus(state)).toEqual({ line: 1, column: 15, words: 4, selectedWords: 2 });
  });
});
