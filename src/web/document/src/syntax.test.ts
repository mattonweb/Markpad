import { indentMore } from '@codemirror/commands';
import { ensureSyntaxTree, getIndentUnit } from '@codemirror/language';
import { EditorState, type Transaction } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { TabMode } from './bridge';
import { dataLanguage, isMarkdownMode, type DataMode } from './syntax';

/**
 * Creates a data file's state.
 * @param mode The data mode.
 * @param doc The text.
 * @returns The state.
 */
function stateOf(mode: DataMode, doc: string): EditorState {
  return EditorState.create({ doc, extensions: dataLanguage(mode) });
}

/**
 * Lists the names of the syntax nodes a state's whole text parses into.
 * @param state The state.
 * @returns The names, in document order.
 */
function nodeNames(state: EditorState): string[] {
  const names: string[] = [];
  ensureSyntaxTree(state, state.doc.length, 5000)?.iterate({ enter: (node) => void names.push(node.name) });
  return names;
}

describe('isMarkdownMode', () => {
  it('holds for the three Markdown modes', () => {
    const modes: TabMode[] = ['livePreview', 'source', 'read'];
    expect(modes.every(isMarkdownMode)).toBe(true);
  });

  it('does not hold for plain text, YAML or TOML', () => {
    const modes: TabMode[] = ['plainText', 'yaml', 'toml'];
    expect(modes.some(isMarkdownMode)).toBe(false);
  });
});

describe('dataLanguage', () => {
  it('parses YAML into keys and values', () => {
    const names = nodeNames(stateOf('yaml', 'bed: north\nrows:\n  - beans\n  - peas\n'));
    expect(names).toEqual(expect.arrayContaining(['Pair', 'Key', 'BlockSequence']));
  });

  it('parses TOML into its tokens', () => {
    const state = stateOf('toml', '[greenhouse]\nvents = 4 # opened by hand\n');
    expect(nodeNames(state)).toEqual(expect.arrayContaining(['comment', 'number']));
  });

  it('indents YAML with two spaces', () => {
    expect(getIndentUnit(stateOf('yaml', ''))).toBe(2);
    let state = stateOf('yaml', 'rows:\n- beans');
    state = state.update({ selection: { anchor: state.doc.length } }).state;
    indentMore({ state, dispatch: (transaction: Transaction) => void (state = transaction.state) });
    expect(state.doc.toString()).toBe('rows:\n  - beans');
  });
});
