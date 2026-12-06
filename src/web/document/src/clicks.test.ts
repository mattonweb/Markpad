import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { wordSelection } from './clicks';

const state = EditorState.create({ doc: 'Some **bold carrots** here' });

describe('wordSelection', () => {
  it('selects the word at the first click when the pointer has not moved', () => {
    const range = wordSelection(state, 9, 9);

    expect(state.sliceDoc(range.from, range.to)).toBe('bold');
  });

  it('selects the word when the click lands at its end', () => {
    const range = wordSelection(state, 11, 11);

    expect(state.sliceDoc(range.from, range.to)).toBe('bold');
  });

  it('extends to the word the pointer is dragged forward to', () => {
    const range = wordSelection(state, 9, 24);

    expect([range.anchor, range.head, state.sliceDoc(range.from, range.to)]).toEqual([7, 26, 'bold carrots** here']);
  });

  it('extends backwards to the word the pointer is dragged back to', () => {
    const range = wordSelection(state, 15, 2);

    expect([range.anchor, range.head]).toEqual([19, 0]);
  });

  it('selects nothing at a click between words', () => {
    const range = wordSelection(state, 5, 5);

    expect(range.empty).toBe(true);
  });
});
