import { history, undo } from '@codemirror/commands';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { LoadMessage } from './bridge';
import { toWireChanges } from './changes';
import { editKept, openTab } from './editorTab';
import { taskAt, taskEdit } from './tasks';

const text = '- [ ] Sow beans\n- [x] Order seeds\n- [X] Dig\n';

describe('taskAt', () => {
  const state = EditorState.create({ doc: text });

  it('reads a box as done or not, whichever case its x is', () => {
    expect([taskAt(state, 2), taskAt(state, 18), taskAt(state, 36)]).toEqual([false, true, true]);
  });

  it('finds no box anywhere else, so a wrong place changes nothing', () => {
    expect([0, 3, text.length, 5000].map((position) => taskAt(state, position))).toEqual(Array(4).fill(undefined));
  });
});

describe('ticking a task in a tab that is not in the view', () => {
  const message = { type: 'load', tabId: 'a', text, version: 1, mode: 'read', cursor: 0, scrollTop: 0 } as LoadMessage;

  it('sends two quick ticks as one character each, in the right places', () => {
    const tab = openTab(message, 'livePreview', history());
    editKept(tab, taskEdit(2, true));
    editKept(tab, taskEdit(18, false));
    expect(tab.state.doc.toString()).toBe('- [x] Sow beans\n- [ ] Order seeds\n- [X] Dig\n');
    expect(tab.pending === undefined ? [] : toWireChanges(tab.pending)).toEqual([
      { from: 3, to: 4, insert: 'x' },
      { from: 19, to: 20, insert: ' ' },
    ]);
  });

  it('leaves each tick to undo on its own', () => {
    const tab = openTab(message, 'livePreview', history());
    editKept(tab, taskEdit(2, true));
    editKept(tab, taskEdit(18, false));
    undo({ state: tab.state, dispatch: (transaction) => (tab.state = transaction.state) });
    expect(tab.state.doc.toString()).toBe('- [x] Sow beans\n- [x] Order seeds\n- [X] Dig\n');
  });
});
