import { CompletionContext } from '@codemirror/autocomplete';
import { markdown } from '@codemirror/lang-markdown';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { type BlockCommand, completeSlash, slashChange, slashFilterAt, slashMenu } from './slash';

/**
 * Makes an editor state with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @param menu Whether the slash menu is on, as in Live Preview.
 * @returns The state.
 */
function stateOf(marked: string, menu = true): EditorState {
  return EditorState.create({
    doc: marked.replace('|', ''),
    selection: { anchor: marked.indexOf('|') },
    extensions: menu ? [markdown(), slashMenu()] : [markdown()],
  });
}

/**
 * Chooses a block for the slash before the cursor.
 * @param marked The text with its cursor marked by `|`, just after the slash's filter.
 * @param command The block.
 * @returns The state after.
 */
function chosen(marked: string, command: BlockCommand): EditorState {
  const state = stateOf(marked);
  const to = state.selection.main.head;
  return state.update(slashChange(state, state.doc.lineAt(to).from, to, command)).state;
}

/**
 * Chooses a block for the slash before the cursor.
 * @param marked The text with its cursor marked by `|`, just after the slash's filter.
 * @param command The block.
 * @returns The text after, with its cursor marked the same way.
 */
function choose(marked: string, command: BlockCommand): string {
  const after = chosen(marked, command);
  const text = after.doc.toString();
  const head = after.selection.main.head;
  return text.slice(0, head) + '|' + text.slice(head);
}

/**
 * Asks for the menu's labels with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @param menu Whether the slash menu is on.
 * @returns The labels and where the filter starts, or `null` for no menu.
 */
function complete(marked: string, menu = true): { from: number; labels: string[] } | null {
  const state = stateOf(marked, menu);
  const result = completeSlash(new CompletionContext(state, state.selection.main.head, false), () => undefined);
  return result === null ? null : { from: result.from, labels: result.options.map((option) => option.label) };
}

/**
 * Finds the slash's filter at the cursor.
 * @param marked The text with its cursor marked by `|`.
 * @returns The filter, or `undefined` for none.
 */
function filterAt(marked: string): string | undefined {
  const state = stateOf(marked);
  return slashFilterAt(state, state.selection.main.head);
}

describe('slashFilterAt', () => {
  it('finds what is typed after a slash that starts the line', () => {
    expect(filterAt('Beds\n\n/tab|')).toBe('tab');
    expect(filterAt('/|')).toBe('');
  });

  it('opens nowhere else', () => {
    expect(filterAt('Sow /be|')).toBeUndefined();
    expect(filterAt('  /be|')).toBeUndefined();
    expect(filterAt('/two words|')).toBeUndefined();
    expect(filterAt('//|')).toBeUndefined();
    expect(filterAt('/be|ds')).toBeUndefined();
  });

  it('leaves a slash in code alone', () => {
    expect(filterAt('```\n/|\n```')).toBeUndefined();
    expect(filterAt('~~~js\nrows = 4\n/|')).toBeUndefined();
  });
});

describe('completeSlash', () => {
  it('lists every block in the menu order after a slash alone', () => {
    const result = complete('Beds\n\n/|');
    expect(result?.from).toBe(7);
    expect(result?.labels.slice(0, 3)).toEqual(['Heading 1', 'Heading 2', 'Heading 3']);
    expect(result?.labels).toContain('Mermaid diagram');
    expect(result?.labels.at(-1)).toBe('Horizontal rule');
  });

  it('starts the filter after the slash', () => {
    expect(complete('/ma|')?.from).toBe(1);
  });

  it('stays off where the menu is not on, as in Source mode', () => {
    expect(complete('/|', false)).toBeNull();
  });
});

describe('slashChange', () => {
  it('replaces the slash with a toolbar command', () => {
    expect(choose('Beds\n\n/h2|', 'heading2')).toBe('Beds\n\n## |');
    expect(choose('/bul|', 'bulletList')).toBe('- |');
  });

  it('inserts a block only the menu has, with the cursor inside', () => {
    expect(choose('/call|', 'callout')).toBe('> [!note]\n> |\n');
    expect(choose('/math|', 'math')).toBe('$$\n|\n$$\n');
    expect(choose('/mer|', 'mermaid')).toBe('```mermaid\n|\n```\n');
  });

  it('puts a blank line between text and a block, so a rule does not underline a heading', () => {
    expect(choose('Beds\n/rule|', 'rule')).toBe('Beds\n\n---\n|');
    expect(chosen('Beds\n/tab|\nRows', 'table').doc.toString()).toBe(
      'Beds\n\n| Column | Column |\n| ------ | ------ |\n|        |        |\n\nRows',
    );
  });

  it('takes the slash away with the block in one change, so one undo takes both back', () => {
    const state = stateOf('Beds\n\n/rule|');
    const transaction = state.update(slashChange(state, 6, 11, 'rule'));
    expect(transaction.changes.invert(state.doc).apply(transaction.state.doc).toString()).toBe('Beds\n\n/rule');
  });
});
