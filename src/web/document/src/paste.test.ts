import { markdown } from '@codemirror/lang-markdown';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { convertsPaste, inCode, insertBlocks } from './paste';

/**
 * Makes a Markdown state with the cursor at a position, which leaves the parsing to the code under test.
 * @param doc The text.
 * @param cursor Where the cursor is.
 * @returns The state.
 */
function stateAt(doc: string, cursor: number): EditorState {
  return EditorState.create({ doc, selection: { anchor: cursor }, extensions: [markdown()] });
}

describe('convertsPaste', () => {
  it('sends a paste with HTML to the host', () => {
    expect(convertsPaste('<b>Beans</b>', false, false)).toBe(true);
  });

  it('leaves a paste with no HTML to the editor', () => {
    expect(convertsPaste('', false, false)).toBe(false);
  });

  it('leaves a plain-text paste to the editor', () => {
    expect(convertsPaste('<b>Beans</b>', true, false)).toBe(false);
  });

  it('leaves a paste into code to the editor', () => {
    expect(convertsPaste('<b>Beans</b>', false, true)).toBe(false);
  });
});

describe('insertBlocks', () => {
  /**
   * Inserts a list at a cursor and gives the text after it, with the cursor marked by a bar.
   * @param doc The text, with a bar where the cursor is.
   * @returns The text after the insert, with a bar where the cursor is.
   */
  function insertList(doc: string): string {
    const cursor = doc.indexOf('|');
    const state = EditorState.create({ doc: doc.replace('|', ''), selection: { anchor: cursor } });
    const result = state.update(insertBlocks(state, '- Beans\n- Peas')).state;
    const head = result.selection.main.head;
    return result.doc.sliceString(0, head) + '|' + result.doc.sliceString(head);
  }

  it('parts blocks from the text before and after them on a line', () => {
    expect(insertList('Sow |now')).toBe('Sow\n\n- Beans\n- Peas|\n\nnow');
  });

  it('parts blocks from the lines around a blank line', () => {
    expect(insertList('Rows\n|\nBeds')).toBe('Rows\n\n- Beans\n- Peas|\n\nBeds');
  });

  it('keeps the blank lines already around them', () => {
    expect(insertList('Rows\n\n|\n\nBeds')).toBe('Rows\n\n- Beans\n- Peas|\n\nBeds');
  });

  it('adds nothing in an empty document', () => {
    expect(insertList('|')).toBe('- Beans\n- Peas|');
  });

  it('puts the cursor on the line below an image, making one at the end of the document', () => {
    const insertImage = (doc: string): string => {
      const state = EditorState.create({ doc: doc.replace('|', ''), selection: { anchor: doc.indexOf('|') } });
      const result = state.update(insertBlocks(state, '![train](train.jpg)', true)).state;
      const head = result.selection.main.head;
      return result.doc.sliceString(0, head) + '|' + result.doc.sliceString(head);
    };
    expect(insertImage('Trains\n|')).toBe('Trains\n\n![train](train.jpg)\n|');
    expect(insertImage('Sow |now')).toBe('Sow\n\n![train](train.jpg)\n|\nnow');
    expect(insertImage('Rows\n|\n\nBeds')).toBe('Rows\n\n![train](train.jpg)\n|\nBeds');
    expect(insertImage('|\nBeds')).toBe('![train](train.jpg)\n|\nBeds');
  });
});

describe('inCode', () => {
  it('finds the cursor in a fenced code block', () => {
    expect(inCode(stateAt('Rows\n\n```\nlet beans = 3;\n```\n', 12))).toBe(true);
  });

  it('finds the cursor in a code span', () => {
    expect(inCode(stateAt('Run `dig now` first', 8))).toBe(true);
  });

  it('finds the cursor in text outside code', () => {
    expect(inCode(stateAt('Run `dig` first', 13))).toBe(false);
  });
});
