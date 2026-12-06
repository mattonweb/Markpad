// Double-click in Live Preview selects the word that was under the pointer when the first click landed. The first click
// moves the cursor onto its line, which shows that line's hidden syntax and moves its text along (LIVE-1), so the
// second click lands on whatever moved under the pointer, often a `*` or a `[`. The word is taken from where the
// first click was, before anything moved.
import { EditorSelection, type EditorState, type Extension, Prec, type SelectionRange } from '@codemirror/state';
import { EditorView, type MouseSelectionStyle, ViewPlugin, type ViewUpdate } from '@codemirror/view';

/** How far, in pixels, the pointer may move before a double-click becomes a drag. */
const dragPixels = 3;

/**
 * Gets the selection a double-click makes: the word at the first click, extended to the word the pointer has been
 * dragged to. A click on no word selects nothing.
 * @param state The editor state.
 * @param start Where the first click landed.
 * @param current Where the pointer is now, or the first click's position if it has not been dragged.
 * @returns The selection, running backwards when the drag went back.
 */
export function wordSelection(state: EditorState, start: number, current: number): SelectionRange {
  const first = state.wordAt(start) ?? EditorSelection.cursor(start);
  const last = state.wordAt(current) ?? EditorSelection.cursor(current);
  return last.from < first.from
    ? EditorSelection.range(first.to, last.from)
    : EditorSelection.range(first.from, Math.max(first.to, last.to));
}

/** Remembers where each single click landed, in the text as it was before the click moved anything. */
class Presses {
  /** Where the last single click landed, if it was on the text rather than a widget, checkbox or link. */
  pressed: number | undefined;

  /**
   * Keeps the click's position on its text through edits.
   * @param update The update.
   */
  update(update: ViewUpdate): void {
    if (update.docChanged && this.pressed !== undefined) {
      this.pressed = update.changes.mapPos(this.pressed);
    }
  }

  /**
   * Notes where a single click landed, before the editor handles it.
   * @param event The press.
   * @param view The editor.
   */
  press(event: MouseEvent, view: EditorView): void {
    if (event.detail > 1) {
      return;
    }

    const target = event.target instanceof Element ? event.target : null;
    const onText = target?.closest('.cm-lp-widget, .cm-lp-task') === null;
    this.pressed = onText ? (view.posAtCoords({ x: event.clientX, y: event.clientY }) ?? undefined) : undefined;
  }
}

const presses = ViewPlugin.fromClass(Presses, {
  eventHandlers: {
    mousedown(event, view) {
      this.press(event, view);
      return false;
    },
  },
});

/**
 * Makes a plain double-click's selection from the first click's word. Double-clicks with a modifier, and those whose
 * first click was not on the text, are left to the editor.
 * @param view The editor.
 * @param event The second press.
 * @returns The selection style, or null to let the editor choose.
 */
function doubleClick(view: EditorView, event: MouseEvent): MouseSelectionStyle | null {
  const pressed = view.plugin(presses)?.pressed;
  const modified = event.shiftKey || event.ctrlKey || event.altKey || event.metaKey;
  if (event.detail !== 2 || modified || pressed === undefined) {
    return null;
  }

  let start = pressed;
  const { clientX, clientY } = event;
  return {
    get(moved) {
      const dragged = Math.abs(moved.clientX - clientX) > dragPixels || Math.abs(moved.clientY - clientY) > dragPixels;
      const current = dragged ? view.posAtCoords({ x: moved.clientX, y: moved.clientY }, false) : start;
      return EditorSelection.create([wordSelection(view.state, start, current)]);
    },
    update(update) {
      if (update.docChanged) {
        start = update.changes.mapPos(start);
      }

      return false;
    },
  };
}

/**
 * Gets Live Preview's double-click: the word under the first click, even after the line's syntax has shown.
 * @returns The extensions.
 */
export function doubleClickWords(): Extension {
  // First, so every press is noted, even one that Live Preview's own handler takes for a widget or a checkbox.
  return [Prec.highest(presses), EditorView.mouseSelectionStyle.of(doubleClick)];
}
