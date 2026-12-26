// Ticking tasks in Read mode (PRD NAV-9). The host enables only the boxes of the document's own tasks and writes where
// each is in the text; the box the user clicked is then changed in the text. Ticking changes no other character's
// place, so the other boxes stay right and the document needs no new render.

/** Ticks a task in the shown tab's text, given where its box is, and says whether the text had one there. */
export type TickTask = (position: number, done: boolean) => boolean;

/** The task boxes in the rendered view. */
export class ReadTasks {
  /** Whether the view shows the tab's text as it stands, so the boxes' places are right. */
  private followed = false;

  /**
   * Starts listening for ticked boxes, by the mouse or the keyboard.
   * @param view The rendered view.
   * @param tick Ticks a task in the text.
   */
  constructor(
    view: HTMLElement,
    private readonly tick: TickTask,
  ) {
    view.addEventListener('change', (event) => this.onChange(event));
  }

  /**
   * Notes whether the view shows the tab's text as it stands: not from when a tab is selected, whose text may have
   * changed since the view last showed it, until its new render is in the view.
   * @param followed Whether it does.
   */
  follow(followed: boolean): void {
    this.followed = followed;
  }

  /**
   * Changes the task whose box was just ticked or unticked. A box that is not in the text goes back as it was.
   * @param event The box's change.
   */
  private onChange(event: Event): void {
    const box = event.target;
    if (!(box instanceof HTMLInputElement) || box.dataset['taskFrom'] === undefined) {
      return;
    }

    if (this.followed && this.tick(Number(box.dataset['taskFrom']), box.checked)) {
      // Copying a selection reads the attribute, which a click does not change.
      box.toggleAttribute('checked', box.checked);
    } else {
      box.checked = !box.checked;
    }
  }
}
