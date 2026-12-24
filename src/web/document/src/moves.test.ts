import { history, undo, undoDepth } from '@codemirror/commands';
import { EditorState } from '@codemirror/state';
import { describe, expect, it, vi } from 'vitest';
import type { LoadMessage } from './bridge';
import { saveHistory, stateFor } from './moves';

/**
 * Makes a tab's state with one edit in its history: 'Sow the beans.' became 'Sow the broad beans.'.
 * @returns The state after the edit.
 */
function edited(): EditorState {
  const start = EditorState.create({ doc: 'Sow the beans.', extensions: history() });
  return start.update({ changes: { from: 8, insert: 'broad ' } }).state;
}

/**
 * Makes the load message that gives a tab's text to another window.
 * @param state The tab's state.
 * @param saved Whether the message carries the tab's history.
 * @returns The message.
 */
function loadOf(state: EditorState, saved: boolean): LoadMessage {
  const message: LoadMessage = {
    type: 'load',
    tabId: 'a1',
    version: 2,
    mode: 'source',
    text: state.doc.toString(),
    cursor: 4,
    scrollTop: 0,
  };
  return saved ? { ...message, history: saveHistory(state) } : message;
}

/**
 * Undoes the last edit in a state.
 * @param state The state.
 * @returns The state after the undo.
 */
function undone(state: EditorState): EditorState {
  let next = state;
  undo({ state, dispatch: (transaction) => (next = transaction.state) });
  return next;
}

describe('stateFor', () => {
  it('keeps the undo history a tab had in its other window', () => {
    const moved = stateFor(loadOf(edited(), true), history());
    expect(undoDepth(moved)).toBe(1);
    expect(undone(moved).doc.toString()).toBe('Sow the beans.');
  });

  it('puts the cursor where it was', () => {
    expect(stateFor(loadOf(edited(), true), history()).selection.main.head).toBe(4);
  });

  it('starts with no history when the load carries none', () => {
    expect(undoDepth(stateFor(loadOf(edited(), false), history()))).toBe(0);
  });

  it('opens the tab without a history CodeMirror cannot read', () => {
    const logged = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const message = { ...loadOf(edited(), false), history: { length: edited().doc.length, field: { done: 1 } } };
    const state = stateFor(message, history());
    expect(state.doc.toString()).toBe(edited().doc.toString());
    expect(undoDepth(state)).toBe(0);
    expect(logged).toHaveBeenCalledOnce();
    logged.mockRestore();
  });

  it('drops a history written for text of another length', () => {
    const message = { ...loadOf(edited(), true), text: 'Sow the beans.' };
    const state = stateFor(message, history());
    expect(state.doc.toString()).toBe('Sow the beans.');
    expect(undoDepth(state)).toBe(0);
  });
});
