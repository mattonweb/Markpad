import { EditorSelection, EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { replaceTyped, textAcrossLines } from './lineInput';

const text = 'Before.\n\n```js\nconst a = 1;\n```\n\nAfter.\n';

function selecting(anchor: number, head = anchor): EditorState {
  return EditorState.create({ doc: text, selection: EditorSelection.single(anchor, head) });
}

describe('textAcrossLines', () => {
  const typed = (state: EditorState, data: string) => textAcrossLines(state, { inputType: 'insertText', data });
  const ofType = (state: EditorState, inputType: string) => textAcrossLines(state, { inputType, data: null });

  it('leaves typing within a line to the browser', () => {
    expect([typed(selecting(3), 'q'), typed(selecting(1, 7), 'q')]).toEqual([undefined, undefined]);
  });

  it('takes a letter typed over a selection of more than one line, whichever way it was selected', () => {
    expect([typed(selecting(3, 8), 'q'), typed(selecting(36, 3), 'q')]).toEqual(['q', 'q']);
  });

  it('takes text with a line break anywhere', () => {
    expect([typed(selecting(3), 'x\ny'), typed(selecting(3), 'x\r\n')]).toEqual(['x\ny', 'x\r\n']);
  });

  it('takes a deletion only of a selection of more than one line', () => {
    const over = selecting(3, 36);
    expect([ofType(over, 'deleteContentBackward'), ofType(over, 'deleteWordForward')]).toEqual(['', '']);
    expect(ofType(selecting(1, 4), 'deleteContentBackward')).toBeUndefined();
  });

  it('takes a line end that no key made', () => {
    expect([ofType(selecting(3), 'insertParagraph'), ofType(selecting(3), 'insertLineBreak')]).toEqual(['\n', '\n']);
  });

  it('leaves composition and moved text to the editor', () => {
    const over = selecting(3, 36);
    expect(textAcrossLines(over, { inputType: 'insertCompositionText', data: 'に' })).toBeUndefined();
    expect(ofType(over, 'deleteByDrag')).toBeUndefined();
  });
});

describe('replaceTyped', () => {
  it('changes only the selection, so the code block below keeps its lines', () => {
    const edit = replaceTyped(selecting(3, 8), 'q');
    expect(edit.newDoc.toString()).toBe('Befq' + text.slice(8));
    expect([edit.newSelection.main.head, edit.isUserEvent('input.type')]).toEqual([4, true]);
  });

  it('puts the cursor after inserted lines, with every kind of line break as one', () => {
    const edit = replaceTyped(selecting(7), 'x\r\ny');
    expect(edit.newDoc.toString()).toBe('Before.x\ny' + text.slice(7));
    expect(edit.newSelection.main.head).toBe(10);
  });

  it('deletes the selection as a deletion', () => {
    const edit = replaceTyped(selecting(3, 36), '');
    expect(edit.newDoc.toString()).toBe(text.slice(0, 3) + text.slice(36));
    expect(edit.isUserEvent('delete')).toBe(true);
  });
});
