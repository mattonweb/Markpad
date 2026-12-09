import { markdown } from '@codemirror/lang-markdown';
import { EditorSelection, EditorState, type SelectionRange } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { wrapChange } from './markers';

/**
 * Types a character over selections marked by `[` and `]`, or a cursor marked by `|`.
 * @param marked The text with its selections marked.
 * @param typed The character.
 * @returns The text after with its selections marked the same way, or `null` when the character is typed as usual.
 */
function type(marked: string, typed: string): string | null {
  const ranges: SelectionRange[] = [];
  let doc = '';
  let anchor = 0;
  for (const character of marked) {
    if (character === '|') {
      ranges.push(EditorSelection.cursor(doc.length));
    } else if (character === '[') {
      anchor = doc.length;
    } else if (character === ']') {
      ranges.push(EditorSelection.range(anchor, doc.length));
    } else {
      doc += character;
    }
  }

  const selection = EditorSelection.create(ranges);
  const extensions = [markdown(), EditorState.allowMultipleSelections.of(true)];
  const state = EditorState.create({ doc, selection, extensions });
  const spec = wrapChange(state, typed);
  if (spec === null) {
    return null;
  }

  const after = state.update(spec).state;
  const text = after.doc.toString();
  return [...after.selection.ranges]
    .reverse()
    .reduce(
      (marks, range) =>
        marks.slice(0, range.from) + '[' + marks.slice(range.from, range.to) + ']' + marks.slice(range.to),
      text,
    );
}

describe('wrapChange', () => {
  it('wraps the selection in each marker and keeps it selected', () => {
    expect(type('Sow [beans] now.', '*')).toBe('Sow *[beans]* now.');
    expect(type('Sow [beans] now.', '_')).toBe('Sow _[beans]_ now.');
    expect(type('Sow [beans] now.', '`')).toBe('Sow `[beans]` now.');
    expect(type('Sow [beans] now.', '~')).toBe('Sow ~[beans]~ now.');
    expect(type('Sow [beans] now.', '=')).toBe('Sow =[beans]= now.');
  });

  it('makes bold when typed twice', () => {
    const once = type('Sow [beans] now.', '*') ?? '';
    expect(type(once, '*')).toBe('Sow **[beans]** now.');
  });

  it('wraps every selection', () => {
    expect(type('[Peas] and [beans]', '=')).toBe('=[Peas]= and =[beans]=');
  });

  it('types other characters, and markers with nothing selected, as usual', () => {
    expect(type('Sow [beans] now.', 'x')).toBeNull();
    expect(type('Sow | now.', '*')).toBeNull();
    expect(type('[Peas] and | beans', '*')).toBeNull();
  });

  it('types a marker over code as usual', () => {
    expect(type('Use `[rows]` here.', '*')).toBeNull();
    expect(type('```\n[rows = 4]\n```', '_')).toBeNull();
  });

  it('wraps text that stops beside code', () => {
    expect(type('[Use ]`rows`', '*')).toBe('*[Use ]*`rows`');
    expect(type('`rows`[ here]', '*')).toBe('`rows`*[ here]*');
  });
});
