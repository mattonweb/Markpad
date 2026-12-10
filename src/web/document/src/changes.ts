// Turns the editor's changes into the batches the host applies (docs/SDD.md section 5.3), and app shortcuts into the
// commands the host runs. Both are plain functions so they can be tested without a browser.
import type { ChangeSet } from '@codemirror/state';
import type { ShortcutCommand, WireChange } from './bridge';

/**
 * Lists a change set's changes as the host applies them: each range against the text before the batch, in order,
 * never overlapping. A batch composed from many transactions lists them the same way.
 * @param changes The change set.
 * @returns The changes.
 */
export function toWireChanges(changes: ChangeSet): WireChange[] {
  const wire: WireChange[] = [];
  changes.iterChanges((fromA, toA, _fromB, _toB, inserted) => {
    wire.push({ from: fromA, to: toA, insert: inserted.toString() });
  });
  return wire;
}

/** The parts of a key press that decide a shortcut. */
export interface KeyPress {
  readonly key: string;
  readonly ctrlKey: boolean;
  readonly shiftKey: boolean;
  readonly altKey: boolean;
}

/**
 * Finds the app command a key press asks for, if any. Editing keys stay with the editor.
 * @param press The key press.
 * @returns The command, or `undefined` for a key the page keeps.
 */
export function shortcutFor(press: KeyPress): ShortcutCommand | undefined {
  if (!press.ctrlKey || press.altKey) {
    return undefined;
  }

  const key = press.key.toLowerCase();
  // Zoom takes Ctrl+= and Ctrl++ alike, since plus is Shift+= on most keyboards, and the number pad's keys too.
  if (key === '=' || key === '+') {
    return 'zoomIn';
  }

  if (key === '-') {
    return 'zoomOut';
  }

  if (key === 'tab') {
    return press.shiftKey ? 'previousTab' : 'nextTab';
  }

  if (key === 's') {
    return press.shiftKey ? 'saveAs' : 'save';
  }

  if (key === 'e') {
    return press.shiftKey ? 'toggleSource' : 'toggleMode';
  }

  if (press.shiftKey) {
    return undefined;
  }

  // Ctrl+P goes to the host too: the browser's own print would print the page's print copy before the host fills it.
  const plain: Record<string, ShortcutCommand> = {
    o: 'open',
    n: 'newTab',
    w: 'closeTab',
    p: 'print',
    ',': 'settings',
  };
  return plain[key];
}

/** The parts of a mouse wheel turn that decide a zoom. */
export interface WheelTurn {
  readonly ctrlKey: boolean;
  readonly deltaY: number;
}

/**
 * Finds the zoom a turn of the mouse wheel asks for: Ctrl and the wheel turned up draws the document larger, as in a
 * browser (PRD PLAIN-4).
 * @param turn The wheel turn.
 * @returns The command, or `undefined` for a turn that scrolls.
 */
export function zoomFor(turn: WheelTurn): ShortcutCommand | undefined {
  if (!turn.ctrlKey || turn.deltaY === 0) {
    return undefined;
  }

  return turn.deltaY < 0 ? 'zoomIn' : 'zoomOut';
}
