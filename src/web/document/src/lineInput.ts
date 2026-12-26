// Typing and deleting across lines, as edits of the text (PRD LIVE-1). CodeMirror lets the browser change the page and
// reads the change back, but it leaves out the line break after every block drawn as a widget in what it reads
// (@codemirror/view 6.44.5, in `DOMReader`). A change within one line reads only that line. One across lines can read
// the whole note, and then a letter typed over two lines joins each code block's fence to its first line. So an input
// that crosses lines is stopped before the browser acts on it, and made in the text instead.
import type { EditorState, Extension, Transaction } from '@codemirror/state';
import { EditorView } from '@codemirror/view';

/** The inputs that only delete, which with text selected delete the selection. */
const deletes = /^delete(Content|Word)/;

/** The inputs that end a line, when they come from something other than a key. */
const lineEnds: ReadonlySet<string> = new Set(['insertParagraph', 'insertLineBreak']);

/** The part of the browser's `beforeinput` event that says what it is about to do. */
export type PendingInput = Pick<InputEvent, 'inputType' | 'data'>;

/**
 * Gets the text an input puts in place of the selection, when it takes more than one line to do so.
 * @param state The editor state.
 * @param input The input.
 * @returns The text, empty for a deletion, or `undefined` for an input the browser may make itself.
 */
export function textAcrossLines(state: EditorState, input: PendingInput): string | undefined {
  const across = state.selection.ranges.some((range) => state.doc.lineAt(range.from).to < range.to);
  if (deletes.test(input.inputType)) {
    return across ? '' : undefined;
  }

  const text = lineEnds.has(input.inputType) ? '\n' : input.data;
  if (text === null || (input.inputType !== 'insertText' && !lineEnds.has(input.inputType))) {
    return undefined;
  }

  return across || /[\r\n]/.test(text) ? text : undefined;
}

/**
 * Makes the edit an input asks for.
 * @param state The editor state.
 * @param text The text that takes the selection's place, empty to delete it.
 * @returns The transaction, which undo treats as typing or deleting.
 */
export function replaceTyped(state: EditorState, text: string): Transaction {
  const userEvent = text === '' ? 'delete.selection' : 'input.type';
  return state.update(state.replaceSelection(state.toText(text)), { userEvent, scrollIntoView: true });
}

/**
 * Makes an input across lines in the text, after the editor's input handlers have had it as they have any typing.
 * @param event The browser's event.
 * @param view The editor.
 * @returns Whether the input was made here, so the browser leaves it.
 */
function onBeforeInput(event: InputEvent, view: EditorView): boolean {
  if (event.target !== view.contentDOM || !event.cancelable || view.composing || view.state.readOnly) {
    return false;
  }

  const text = textAcrossLines(view.state, event);
  if (text === undefined) {
    return false;
  }

  const { from, to } = view.state.selection.main;
  const insert = () => replaceTyped(view.state, text);
  const handlers = text === '' ? [] : view.state.facet(EditorView.inputHandler);
  if (!handlers.some((handler) => handler(view, from, to, text, insert))) {
    view.dispatch(insert());
  }

  return true;
}

/**
 * Makes typing and deleting across lines safe beside drawn blocks, in every mode.
 * @returns The extension.
 */
export function lineInput(): Extension {
  return EditorView.domEventHandlers({ beforeinput: onBeforeInput });
}
