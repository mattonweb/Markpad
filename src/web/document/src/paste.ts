// Pasting formatted text as Markdown (docs/SDD.md section 4.5). A paste that carries HTML, as a copy from a web page,
// a word processor or Read mode does, goes to the host, which writes it as Markdown and sends it back to insert at
// the cursor, or sends back the plain text when the HTML holds no formatting. Ctrl+Shift+V pastes the plain text,
// and so does a paste into code, where Markdown means nothing.
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import { EditorSelection, type EditorState, type Extension, type TransactionSpec } from '@codemirror/state';
import { EditorView, keymap } from '@codemirror/view';
import { selectedTable } from './previewState';

/** The most HTML a paste sends the host; a larger paste is pasted as plain text. */
const maxHtmlLength = 4 * 1024 * 1024;

/** How long after Ctrl+Shift+V its paste may arrive. */
const plainMilliseconds = 1000;

/** The most time a paste spends parsing up to the cursor before it settles for the tree the editor has. */
const parseMilliseconds = 100;

/** The syntax nodes whose text is code. */
const codeNodes = new Set(['FencedCode', 'CodeBlock', 'InlineCode', 'CodeText']);

/** Until when a paste is plain text, because Ctrl+Shift+V asked for it. */
let plainUntil = 0;

/**
 * Tells whether the cursor is in code: a fenced or indented code block, or a code span. The document is parsed as
 * far as the cursor first, for a paste in a long document the editor has not finished parsing.
 * @param state The editor state.
 * @returns Whether it is.
 */
export function inCode(state: EditorState): boolean {
  const head = state.selection.main.head;
  const tree = ensureSyntaxTree(state, head, parseMilliseconds) ?? syntaxTree(state);
  let node = tree.resolveInner(head, -1);
  while (!codeNodes.has(node.name) && node.parent !== null) {
    node = node.parent;
  }

  return codeNodes.has(node.name);
}

/**
 * Tells whether a paste goes to the host to be written as Markdown.
 * @param html The paste's HTML, or an empty string.
 * @param plain Whether the user asked for plain text.
 * @param code Whether the cursor is in code.
 * @returns Whether it does.
 */
export function convertsPaste(html: string, plain: boolean, code: boolean): boolean {
  return html.length > 0 && html.length <= maxHtmlLength && !plain && !code;
}

/**
 * Inserts Markdown blocks in place of the selection, on lines of their own: text left on the line before or after
 * keeps a line of its own, without the spaces at the split, and a blank line parts the blocks from any text around
 * them, so a pasted table or list does not take in the line after it. The cursor goes to the end of the blocks, or
 * to the start of the line below them, made when there is none, so Live Preview shows an inserted image at once.
 * With the cursor in a table's cell, which holds no blocks, they go below the table.
 * @param state The editor state.
 * @param text The blocks, with no blank line before or after them.
 * @param below Whether the cursor goes to the line below the blocks.
 * @returns The change.
 */
export function insertBlocks(state: EditorState, text: string, below = false): TransactionSpec {
  const table = selectedTable(state);
  const range = table === undefined ? state.selection.main : { from: table.to, to: table.to };
  const first = state.doc.lineAt(range.from);
  const last = state.doc.lineAt(range.to);
  const lead = state.sliceDoc(first.from, range.from);
  const tail = state.sliceDoc(range.to, last.to);
  const from = range.from - (lead.length - lead.trimEnd().length);
  const to = range.to + (tail.length - tail.trimStart().length);
  const before = from > first.from ? '\n\n' : besideLine(state, first.number - 1);
  const lastLine = below && last.number === state.doc.lines ? '\n' : '';
  const after = to < last.to ? '\n\n' : besideLine(state, last.number + 1) || lastLine;
  const end = from + before.length + text.length;
  const changes = { from, to, insert: before + text + after };
  return { changes, selection: EditorSelection.cursor(below ? end + 1 : end) };
}

/**
 * Gets what goes between blocks and the line beside them: a line break, which with the one already there makes a
 * blank line, when that line holds text; nothing when it is blank or there is no such line.
 * @param state The editor state.
 * @param number The line's number, counted from 1.
 * @returns The line break, or an empty string.
 */
function besideLine(state: EditorState, number: number): string {
  const exists = number >= 1 && number <= state.doc.lines;
  return exists && state.doc.line(number).text.trim().length > 0 ? '\n' : '';
}

/**
 * Handles a paste: one with HTML goes to the host, and anything else is left to the editor.
 * @param event The paste.
 * @param view The editor.
 * @param send Sends the paste's HTML and plain text to the host.
 * @returns Whether the paste was taken.
 */
function onPaste(event: ClipboardEvent, view: EditorView, send: (html: string, text: string) => void): boolean {
  const html = event.clipboardData?.getData('text/html') ?? '';
  const plain = Date.now() <= plainUntil;
  plainUntil = 0;
  if (!convertsPaste(html, plain, inCode(view.state))) {
    return false;
  }

  event.preventDefault();
  send(html, event.clipboardData?.getData('text/plain') ?? '');
  return true;
}

/**
 * Takes pastes that carry HTML, and Ctrl+Shift+V for plain text.
 * @param send Sends a paste's HTML and plain text to the host.
 * @returns The extension.
 */
export function pasteInput(send: (html: string, text: string) => void): Extension {
  return [
    keymap.of([
      {
        key: 'Mod-Shift-v',
        run: () => {
          plainUntil = Date.now() + plainMilliseconds;
          return false;
        },
      },
    ]),
    EditorView.domEventHandlers({ paste: (event, view) => onPaste(event, view, send) }),
  ];
}
