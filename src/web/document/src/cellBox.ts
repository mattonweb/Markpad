// The box that edits a table's cell in place in Live Preview (PRD LIVE-13): how it is made, and how what is selected in
// it and what is selected in the note's text turn into one another.
import { EditorSelection } from '@codemirror/state';
import type { TextRange } from './tableCells';
import { cellBoxClass } from './tableWidget';

/**
 * Makes a box. It grows with its text, as the cell does.
 * @param text The cell's text.
 * @returns The box.
 */
export function makeBox(text: string): HTMLTextAreaElement {
  const input = document.createElement('textarea');
  input.className = cellBoxClass;
  input.rows = 1;
  input.spellcheck = false;
  input.setAttribute('aria-label', 'Table cell');
  input.value = text;
  return input;
}

/**
 * Joins a box's lines, as a paste of several leaves them, since a cell is one line.
 * @param input The box.
 */
export function joinLines(input: HTMLTextAreaElement): void {
  if (!input.value.includes('\n')) {
    return;
  }

  const join = (text: string): string => text.replace(/\s*\n\s*/g, ' ');
  const before = join(input.value.slice(0, input.selectionStart));
  input.value = join(input.value);
  input.setSelectionRange(before.length, before.length);
}

/**
 * Turns the box's selection into the editor's.
 * @param input The box.
 * @param at Where the cell's text is in the note.
 * @param written That text. When it is not the box's own, as when a pipe was escaped, the cursor goes to its end.
 * @returns The selection.
 */
export function selectionIn(input: HTMLTextAreaElement, at: TextRange, written: string): EditorSelection {
  const lead = input.value.length - input.value.trimStart().length;
  if (input.value.trim() !== written) {
    return EditorSelection.single(at.to);
  }

  const within = (offset: number): number => at.from + Math.min(Math.max(offset - lead, 0), written.length);
  const start = within(input.selectionStart);
  const end = within(input.selectionEnd);
  return input.selectionDirection === 'backward' ? EditorSelection.single(end, start) : EditorSelection.single(start, end);
}
