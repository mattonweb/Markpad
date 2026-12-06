import { markdown } from '@codemirror/lang-markdown';
import { EditorState, type TransactionSpec } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { addressOf, linkAt, removeLink, setAddress } from './links';

/**
 * Makes a Markdown state, as the editor parses it, with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @returns The state.
 */
function stateAt(marked: string): EditorState {
  const cursor = marked.indexOf('|');
  return EditorState.create({ doc: marked.replace('|', ''), selection: { anchor: cursor }, extensions: [markdown()] });
}

/**
 * Applies a change and gives the text after it, with the cursor marked by a bar.
 * @param state The state before.
 * @param change Makes the change from the state.
 * @returns The text after.
 */
function after(state: EditorState, change: (state: EditorState) => TransactionSpec): string {
  const result = state.update(change(state)).state;
  const head = result.selection.main.head;
  return result.doc.sliceString(0, head) + '|' + result.doc.sliceString(head);
}

describe('linkAt', () => {
  it('finds the link the cursor is in, and its address', () => {
    const state = stateAt('See [the seed l|ist](https://example.com/seeds) now');
    const link = linkAt(state);
    expect(link === undefined ? undefined : state.sliceDoc(link.from, link.to)).toBe(
      '[the seed list](https://example.com/seeds)',
    );
    expect(link === undefined ? undefined : addressOf(state, link)).toBe('https://example.com/seeds');
  });

  it('finds an autolink', () => {
    const state = stateAt('Go to <https://example.com/be|ds>');
    const link = linkAt(state);
    expect(link === undefined ? undefined : addressOf(state, link)).toBe('https://example.com/beds');
  });

  it('reads an address in angle brackets without them', () => {
    const state = stateAt('[Pla|n](<garden plan.md>)');
    const link = linkAt(state);
    expect(link === undefined ? undefined : addressOf(state, link)).toBe('garden plan.md');
  });

  it('finds nothing in an image, outside a link, or with a selection', () => {
    expect(linkAt(stateAt('![Be|d](bed.png)'))).toBeUndefined();
    expect(linkAt(stateAt('Sow beans n|ow [x](y.md)'))).toBeUndefined();
    const selected = EditorState.create({
      doc: '[seeds](seeds.md)',
      selection: { anchor: 1, head: 4 },
      extensions: [markdown()],
    });
    expect(linkAt(selected)).toBeUndefined();
  });
});

describe('setAddress', () => {
  it('changes the address and puts the cursor after the link', () => {
    const state = stateAt('See [se|eds](old.md) now');
    expect(after(state, (current) => setAddress(linkAt(current)!, ' new.md '))).toBe('See [seeds](new.md)| now');
  });

  it('puts an address with a space in angle brackets', () => {
    const state = stateAt('[Pla|n](plan.md)');
    expect(after(state, (current) => setAddress(linkAt(current)!, 'garden plan.md'))).toBe(
      '[Plan](<garden plan.md>)|',
    );
  });
});

describe('removeLink', () => {
  it('keeps the link text and drops the rest', () => {
    const state = stateAt('See [the se|eds](seeds.md) now');
    expect(after(state, (current) => removeLink(current, linkAt(current)!))).toBe('See the seeds| now');
  });

  it('keeps an autolink address as text', () => {
    const state = stateAt('Go to <https://example.com|>');
    expect(after(state, (current) => removeLink(current, linkAt(current)!))).toBe('Go to https://example.com|');
  });
});
