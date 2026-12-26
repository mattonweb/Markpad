// What the editor keeps of each tab, shown or not, and the edits made to a tab that is not shown.
import type { ChangeSet, EditorState, Extension, TransactionSpec } from '@codemirror/state';
import type { LoadMessage } from './bridge';
import { ChangeHistory } from './history';
import { stateFor } from './moves';
import type { EditorMode } from './syntax';

/** One tab's editor state, and what the host has not heard about yet. */
export interface EditorTab {
  state: EditorState;
  mode: EditorMode;
  version: number;
  pending: ChangeSet | undefined;
  scrollTo: number | undefined;
  history: ChangeHistory;
  mapped: number;
}

/**
 * Makes a tab from the text the host sent.
 * @param message The tab's text, where its cursor and view were, and any undo history.
 * @param mode The mode its state is set up for.
 * @param extensions The state's extensions.
 * @returns The tab, with nothing waiting to be sent.
 */
export function openTab(message: LoadMessage, mode: EditorMode, extensions: Extension): EditorTab {
  return {
    state: stateFor(message, extensions),
    mode,
    version: message.version,
    pending: undefined,
    scrollTo: message.scrollTop,
    history: new ChangeHistory(),
    mapped: -1,
  };
}

/**
 * Adds changes to those waiting to be sent.
 * @param tab The tab.
 * @param changes The changes, made after the waiting ones.
 */
export function noteChanges(tab: EditorTab, changes: ChangeSet): void {
  tab.pending = tab.pending === undefined ? changes : tab.pending.compose(changes);
}

/**
 * Edits a tab that is not in the view, in its kept state, whose undo history takes the edit too.
 * @param tab The tab.
 * @param edits The edit, in one or more parts.
 */
export function editKept(tab: EditorTab, ...edits: TransactionSpec[]): void {
  const transaction = tab.state.update(...edits);
  tab.state = transaction.state;
  noteChanges(tab, transaction.changes);
}

/**
 * Gets the line the main cursor is on.
 * @param state The editor state.
 * @returns The line's number.
 */
export function cursorLine(state: EditorState): number {
  return state.doc.lineAt(state.selection.main.head).number;
}
