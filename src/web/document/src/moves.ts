// A tab's undo history, carried to another window when the tab moves there (PRD TAB-4, docs/SDD.md section 12.41).
// CodeMirror writes the history as JSON; the host passes it on untouched and hands it back with the tab's text, only
// when the text is at the version the history was written at. The page checks the text's length as well, since a
// history for other text would undo the wrong edits.
import { historyField } from '@codemirror/commands';
import { EditorState, type Extension } from '@codemirror/state';
import type { EditHistory, LoadMessage } from './bridge';
import { caught } from './errors';

/**
 * Writes a tab's undo history as JSON.
 * @param state The tab's editor state.
 * @returns The history, with the length of the text it belongs to.
 */
export function saveHistory(state: EditorState): EditHistory {
  const json = state.toJSON({ history: historyField }) as { history?: unknown };
  return { length: state.doc.length, field: json.history };
}

/**
 * Makes a loaded tab's editor state: its text with the cursor where it was, and the undo history it had in another
 * window when the load carries one for this text.
 * @param message The tab's text, where its cursor was, and any history.
 * @param extensions The tab's extensions, which hold the history extension.
 * @returns The editor state.
 */
export function stateFor(message: LoadMessage, extensions: Extension): EditorState {
  const cursor = Math.min(message.cursor, message.text.length);
  const fresh = (): EditorState => EditorState.create({ doc: message.text, selection: { anchor: cursor }, extensions });
  const history = message.history;
  if (history === undefined || history.length !== message.text.length) {
    return fresh();
  }

  const selection = { ranges: [{ anchor: cursor, head: cursor }], main: 0 };
  const json = { doc: message.text, selection, history: history.field };
  try {
    return EditorState.fromJSON(json, { extensions }, { history: historyField });
  } catch (error: unknown) {
    // A history CodeMirror cannot read costs only the undo steps: the tab opens with its text, as any load does.
    caught('restoring undo history', error);
    return fresh();
  }
}
