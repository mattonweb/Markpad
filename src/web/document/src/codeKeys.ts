// The up and down arrows in a code block. CodeMirror steps by half the height of the first short line it finds, often a
// large heading, which skips over code's shorter lines. A step shorter than any line always lands on the next one.
import { EditorSelection, type Extension, Prec, type SelectionRange } from '@codemirror/state';
import { type EditorView, keymap } from '@codemirror/view';
import { codeBlockAt } from './codeBlocks';

/** How far past a line's edge the next line is looked for, in pixels: half a fence line, the shortest there is. */
const stepPixels = 8;

/**
 * Moves one cursor a line up or down, or to the line's end when there is no other line.
 * @param view The editor.
 * @param range The cursor or selection.
 * @param down Whether it moves down.
 * @param extend Whether the selection grows, as with Shift, rather than moves.
 * @returns Where it goes.
 */
function step(view: EditorView, range: SelectionRange, down: boolean, extend: boolean): SelectionRange {
  if (!extend && !range.empty) {
    return EditorSelection.cursor(down ? range.to : range.from);
  }

  const next = view.moveVertically(range, down, stepPixels);
  const moved = next.head === range.head ? view.moveToLineBoundary(range, down) : next;
  return extend ? EditorSelection.range(range.anchor, moved.head, moved.goalColumn) : moved;
}

/**
 * Moves the selection a line up or down when it is in a code block.
 * @param view The editor.
 * @param down Whether it moves down.
 * @param extend Whether the selection grows.
 * @returns Whether it moved; elsewhere the editor's own keys do it.
 */
function moveLine(view: EditorView, down: boolean, extend: boolean): boolean {
  const { selection } = view.state;
  if (codeBlockAt(view.state, selection.main.head) === undefined) {
    return false;
  }

  const ranges = selection.ranges.map((range) => step(view, range, down, extend));
  const next = EditorSelection.create(ranges, selection.mainIndex);
  view.dispatch({ selection: next, scrollIntoView: true, userEvent: 'select' });
  return true;
}

/**
 * Gets the up and down arrows for code blocks.
 * @returns The extension.
 */
export function codeArrows(): Extension {
  const arrow = (key: string, down: boolean) => ({
    key,
    run: (view: EditorView) => moveLine(view, down, false),
    shift: (view: EditorView) => moveLine(view, down, true),
  });
  return Prec.high(keymap.of([arrow('ArrowUp', false), arrow('ArrowDown', true)]));
}
