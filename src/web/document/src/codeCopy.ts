// The Copy button of a code block in Live Preview, at the box's top right corner while the mouse is over the block, as
// in Read mode (PRD NAV-8). The button is part of what the editor draws, so it scrolls and moves with the block.
import { type Extension } from '@codemirror/state';
import { type EditorView, ViewPlugin, type ViewUpdate, WidgetType } from '@codemirror/view';
import { type CodeBlock, codeBlockAt, codeText } from './codeBlocks';
import { confirmMilliseconds } from './copy';
import { caught } from './errors';

/** The class of the button. */
const buttonClass = 'cm-lp-copy';

/** Which edge of the box a hidden fence line is: both, for a fence with nothing after it. */
export type CodeEdge = 'top' | 'bottom' | 'only';

/**
 * Finds the code block an element of the editor is in.
 * @param view The editor.
 * @param element The element.
 * @returns The block, or `undefined`.
 */
function blockOf(view: EditorView, element: Element): CodeBlock | undefined {
  return codeBlockAt(view.state, view.posAtDOM(element));
}

/**
 * Copies the code of the block a button is in, then says for a moment how it went.
 * @param view The editor.
 * @param button The button.
 */
async function copyCode(view: EditorView, button: HTMLButtonElement): Promise<void> {
  const block = blockOf(view, button);
  if (block === undefined) {
    return;
  }

  try {
    await navigator.clipboard.writeText(codeText(view.state.doc, block));
    button.textContent = 'Copied';
  } catch (error) {
    caught('copying code', error);
    button.textContent = 'Could not copy';
  }

  window.setTimeout(() => (button.textContent = 'Copy'), confirmMilliseconds);
}

/**
 * Makes a block's button. A press on it leaves the cursor and the focus where they are.
 * @param view The editor.
 * @returns The button.
 */
function copyButton(view: EditorView): HTMLButtonElement {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'markpad-copy ' + buttonClass;
  button.textContent = 'Copy';
  button.title = 'Copy code';
  button.setAttribute('aria-label', 'Copy code');
  button.addEventListener('mousedown', (event) => event.preventDefault());
  button.addEventListener('click', () => void copyCode(view, button));
  return button;
}

/**
 * Tells whether an event is on a block's button, which the editor then leaves alone.
 * @param event The event.
 * @returns Whether it is.
 */
function isOnButton(event: Event): boolean {
  return event.target instanceof Element && event.target.closest('.' + buttonClass) !== null;
}

/** A fence line while the selection is elsewhere: the box's top or bottom edge, as tall as the line it stands for. */
export class EdgeWidget extends WidgetType {
  /**
   * Creates the edge.
   * @param edge Which edge it is.
   */
  constructor(readonly edge: CodeEdge) {
    super();
  }

  /**
   * Tells whether another edge is the same.
   * @param other The other edge.
   * @returns Whether it is.
   */
  override eq(other: EdgeWidget): boolean {
    return other.edge === this.edge;
  }

  /**
   * Builds the edge, with the button on the top one.
   * @param view The editor.
   * @returns The element.
   */
  override toDOM(view: EditorView): HTMLElement {
    const element = document.createElement('div');
    element.className = `cm-lp-codeedge cm-lp-codeedge-${this.edge}`;
    if (this.edge !== 'bottom') {
      element.append(copyButton(view));
    }

    return element;
  }

  /** The edge's height before it is drawn, which the style sheet sets. */
  override get estimatedHeight(): number {
    return this.edge === 'only' ? 32 : 16;
  }

  /**
   * Lets the editor see clicks on the edge, which put the cursor in the block, but not those on the button.
   * @param event The event.
   * @returns Whether the editor ignores it.
   */
  override ignoreEvent(event: Event): boolean {
    return isOnButton(event);
  }
}

/** The button in the box's first line, while that line is text. */
export class CopyWidget extends WidgetType {
  /**
   * Tells whether another matches: every one does.
   * @returns Always.
   */
  override eq(): boolean {
    return true;
  }

  /**
   * Builds the button in an empty element, so the cursor at the line's end is drawn there and not at the button.
   * @param view The editor.
   * @returns The element.
   */
  override toDOM(view: EditorView): HTMLElement {
    const element = document.createElement('span');
    element.append(copyButton(view));
    return element;
  }

  /**
   * Keeps the editor from handling clicks on the button.
   * @param event The event.
   * @returns Whether the editor ignores it.
   */
  override ignoreEvent(event: Event): boolean {
    return isOnButton(event);
  }
}

/** Shows the button of the block under the mouse. */
class CopyHover {
  /** A position in the block under the mouse. */
  private over: number | undefined;

  /**
   * Starts with no button shown.
   * @param view The editor.
   */
  constructor(private readonly view: EditorView) {}

  /**
   * Follows the block under the mouse through edits, and shows its button again when it is drawn anew.
   * @param update The update.
   */
  update(update: ViewUpdate): void {
    if (this.over !== undefined) {
      this.over = update.changes.mapPos(this.over);
      this.show();
    }
  }

  /**
   * Notes the block under the mouse.
   * @param target The element the mouse is over, or `null` when it left the editor.
   */
  follow(target: EventTarget | null): void {
    const line = target instanceof Element ? target.closest('.cm-lp-codeline, .cm-lp-codeedge') : null;
    const over = line === null ? undefined : this.view.posAtDOM(line);
    if (over !== this.over) {
      this.over = over;
      this.show();
    }
  }

  /** Shows the button of the block under the mouse and hides the others, once the editor has drawn them. */
  private show(): void {
    this.view.requestMeasure({
      key: this,
      read: (view) => {
        const block = this.over === undefined ? undefined : codeBlockAt(view.state, this.over);
        const buttons = [...view.contentDOM.querySelectorAll('.' + buttonClass)];
        return buttons.map((button) => [button, block !== undefined && blockOf(view, button) === block] as const);
      },
      write: (buttons) => buttons.forEach(([button, shown]) => button.classList.toggle('cm-lp-copy-shown', shown)),
    });
  }
}

/**
 * Gets the extension that shows a code block's Copy button while the mouse is over the block.
 * @returns The extension.
 */
export function codeCopyButtons(): Extension {
  return ViewPlugin.fromClass(CopyHover, {
    eventObservers: {
      mouseover(event) {
        this.follow(event.target);
      },
      mouseleave() {
        this.follow(null);
      },
    },
  });
}
