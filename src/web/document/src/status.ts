// What the status bar shows about the editor (PRD EDIT-9): the cursor's line and column, and the words in the
// document and in the selection. The page counts the words, so a selection and the whole document are counted the
// same way. Reports wait for a pause, since counting a large document on every keystroke would slow typing.
import type { EditorState, Extension, Text } from '@codemirror/state';
import { ViewPlugin, type ViewUpdate } from '@codemirror/view';

/** The cursor's place and the word counts. */
export interface TextStatus {
  /** The main cursor's line, from 1. */
  readonly line: number;

  /** The main cursor's column, from 1, in characters from the start of its line. */
  readonly column: number;

  /** The words in the document. */
  readonly words: number;

  /** The words in the main selection, or `null` when nothing is selected. */
  readonly selectedWords: number | null;
}

/** How long the cursor and the text must stay still before a report goes to the host. */
const pauseMilliseconds = 150;

/**
 * A word: letters, marks and digits, with an apostrophe or a hyphen between two of them, so `don't` and `well-known`
 * are one word each and Markdown's own characters, such as `#`, `*` and `-`, are none. CJK text has no spaces between
 * words, so each of its characters counts as one.
 */
const cjk = String.raw`\p{Script=Han}\p{Script=Hiragana}\p{Script=Katakana}`;
const letter = String.raw`(?:(?![${cjk}])[\p{L}\p{M}\p{N}])`;
const word = new RegExp(`[${cjk}]|${letter}+(?:['’-]${letter}+)*`, 'gu');

/** The word counts of documents already counted. A document's text never changes, so its count never does. */
const counted = new WeakMap<Text, number>();

/**
 * Counts the words in a text.
 * @param text The text.
 * @returns The count.
 */
export function countWords(text: string): number {
  return text.match(word)?.length ?? 0;
}

/**
 * Gets the cursor's place and the word counts for an editor state.
 * @param state The state.
 * @returns The status.
 */
export function textStatus(state: EditorState): TextStatus {
  const range = state.selection.main;
  const line = state.doc.lineAt(range.head);
  let words = counted.get(state.doc);
  if (words === undefined) {
    words = countWords(state.doc.toString());
    counted.set(state.doc, words);
  }

  return {
    line: line.number,
    column: range.head - line.from + 1,
    words,
    selectedWords: range.empty ? null : countWords(state.sliceDoc(range.from, range.to)),
  };
}

/**
 * Gets the extension that reports the status after each pause in typing or moving the cursor, and once when a tab's
 * state takes the view.
 * @param send Sends a report.
 * @returns The extension.
 */
export function statusReports(send: (status: TextStatus) => void): Extension {
  return ViewPlugin.define((view) => {
    let timer = window.setTimeout(() => send(textStatus(view.state)), pauseMilliseconds);
    return {
      update(update: ViewUpdate): void {
        if (update.docChanged || update.selectionSet) {
          window.clearTimeout(timer);
          timer = window.setTimeout(() => send(textStatus(update.view.state)), pauseMilliseconds);
        }
      },
      destroy(): void {
        window.clearTimeout(timer);
      },
    };
  });
}
