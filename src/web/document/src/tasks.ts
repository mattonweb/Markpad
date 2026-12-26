// A task's box in the text, `[ ]` or `[x]`, which Live Preview (PRD LIVE-4) and Read mode (PRD NAV-9) tick alike.
import type { EditorState, TransactionSpec } from '@codemirror/state';

/**
 * Reads the task's box at a position.
 * @param state The editor state.
 * @param position Where the box's `[` is.
 * @returns Whether the task is done, or `undefined` when the text there is not a task's box.
 */
export function taskAt(state: EditorState, position: number): boolean | undefined {
  const box = /^\[([ xX])\]$/.exec(state.sliceDoc(position, position + 3));
  return box === null ? undefined : box[1] !== ' ';
}

/**
 * Ticks or unticks a task, as one character's change (PRD LIVE-5).
 * @param position Where the box's `[` is.
 * @param done Whether the task is to be done.
 * @returns The edit.
 */
export function taskEdit(position: number, done: boolean): TransactionSpec {
  const changes = { from: position + 1, to: position + 2, insert: done ? 'x' : ' ' };
  return { changes, userEvent: 'input.toggle' };
}
