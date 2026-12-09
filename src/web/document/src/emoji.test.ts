import { CompletionContext } from '@codemirror/autocomplete';
import { markdown } from '@codemirror/lang-markdown';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { completeEmoji, EmojiShortcodes, matchShortcodes, shortcodeAt } from './emoji';

/** Four of Markdig's entries, in the shape the host sends. */
const shortcodes = new EmojiShortcodes();
shortcodes.remember({
  type: 'emoji',
  emoji: [
    [':bean:', '🫘'],
    [':seedling:', '🌱'],
    [':sunflower:', '🌻'],
    [':sweet_potato:', '🍠'],
  ],
});

/**
 * Asks for emoji suggestions with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @returns Where the suggestions replace from, or `null` when there are none.
 */
function suggestFrom(marked: string): number | null {
  const state = EditorState.create({
    doc: marked.replace('|', ''),
    selection: { anchor: marked.indexOf('|') },
    extensions: markdown(),
  });
  return completeEmoji(new CompletionContext(state, marked.indexOf('|'), false), shortcodes.all())?.from ?? null;
}

describe('shortcodeAt', () => {
  it('finds a colon and two characters after a space or at the line start', () => {
    expect(shortcodeAt('Sow :se')).toBe(':se');
    expect(shortcodeAt(':+1')).toBe(':+1');
    expect(shortcodeAt('(:sun')).toBe(':sun');
  });

  it('finds none after a word or a digit, or with fewer than two characters', () => {
    expect(shortcodeAt('note:se')).toBeUndefined();
    expect(shortcodeAt('at 10:30')).toBeUndefined();
    expect(shortcodeAt('Sow :s')).toBeUndefined();
    expect(shortcodeAt('Sow :se ')).toBeUndefined();
  });
});

describe('completeEmoji', () => {
  it('replaces from the colon, with the code as the label and the emoji before it', () => {
    expect(suggestFrom('Sow :se|')).toBe(4);
    expect(shortcodes.all()[1]).toEqual({ label: ':seedling:', displayLabel: '🌱  :seedling:' });
  });

  it('matches codes that start with the typed text, then codes with a later word that does', () => {
    const labels = (typed: string): string[] => matchShortcodes(shortcodes.all(), typed).map((option) => option.label);
    expect(labels(':s')).toEqual([':seedling:', ':sunflower:', ':sweet_potato:']);
    expect(labels(':po')).toEqual([':sweet_potato:']);
    expect(labels(':ed')).toEqual([]);
  });

  it('suggests nothing in code, or before the host has sent the shortcodes', () => {
    expect(suggestFrom('```\nSow :se|\n```')).toBeNull();
    expect(suggestFrom('Sow `x :se|`')).toBeNull();
    const state = EditorState.create({ doc: ':se', extensions: markdown() });
    expect(completeEmoji(new CompletionContext(state, 3, false), [])).toBeNull();
  });
});
