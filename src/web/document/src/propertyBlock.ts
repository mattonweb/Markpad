// What the properties block in Live Preview says about the front matter it was drawn from, shared by the files that
// edit it (docs/SDD.md section 12.30): the block's place and hash, its ranges, the class that keeps the editor's hands
// off what is being edited, and what to open again once an edit's new map has redrawn the block.
import type { EditorState } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import { contentHash, type PropertyFormat } from './propertyValues';

/** The class of a part of the block the user can edit, and of everything in it. */
export const editableClass = 'markpad-property-editable';

/** How long an edit waits for its new map to open a box again, in milliseconds. */
const pendingLife = 2000;

/** What the block says about the front matter it was drawn from. */
export interface PropertiesBlock {
  /** Where the block starts in the editor's text now: its opening fence. */
  readonly start: number;

  /** The front matter's language. */
  readonly format: PropertyFormat;

  /** The front matter's text between its fences, as offsets from the block's start. */
  readonly content: readonly [number, number];

  /** The hash of that text when the block was drawn. */
  readonly hash: string;
}

/** A box to open again once the block is redrawn: a property's value, or the box that adds an item to its list. */
export interface PendingBox {
  /** The property's name, as its row shows it. */
  readonly property: string;

  /** Which box to open. */
  readonly part: 'value' | 'item';

  /** When the edit was made, from `performance.now()`. */
  readonly time: number;
}

/** The box each editor opens again after its next redraw. */
const pending = new WeakMap<EditorView, PendingBox>();

/**
 * Reads a range attribute, written `from,to`.
 * @param attribute The attribute's value.
 * @returns The range, or `undefined` when there is none.
 */
export function rangeOf(attribute: string | undefined): readonly [number, number] | undefined {
  const parts = /^([0-9]+),([0-9]+)$/.exec(attribute ?? '');
  return parts === null ? undefined : [Number(parts[1]), Number(parts[2])];
}

/**
 * Reads an offset attribute.
 * @param attribute The attribute's value.
 * @returns The offset, or `undefined` when there is none.
 */
export function offsetOf(attribute: string | undefined): number | undefined {
  return /^[0-9]+$/.test(attribute ?? '') ? Number(attribute) : undefined;
}

/**
 * Tells whether the front matter still holds the text the block was drawn from.
 * @param state The editor state.
 * @param block The block.
 * @returns Whether it does.
 */
export function isCurrent(state: EditorState, block: PropertiesBlock): boolean {
  const from = block.start + block.content[0];
  const to = block.start + block.content[1];
  return to <= state.doc.length && contentHash(state.sliceDoc(from, to)) === block.hash;
}

/**
 * Reads what the block says about its front matter, and where it starts now.
 * @param view The editor.
 * @param element The block widget's element.
 * @param section The properties section.
 * @returns The block, or `undefined` when the section says too little.
 */
export function blockOf(view: EditorView, element: HTMLElement, section: HTMLElement): PropertiesBlock | undefined {
  const content = rangeOf(section.dataset['contentRange']);
  const hash = section.dataset['contentHash'];
  if (content === undefined || hash === undefined) {
    return undefined;
  }

  return { start: view.posAtDOM(element), format: formatOf(section), content, hash };
}

/**
 * Gets the front matter's language.
 * @param section The properties section.
 * @returns The language.
 */
export function formatOf(section: HTMLElement): PropertyFormat {
  return section.dataset['format'] === 'toml' ? 'toml' : 'yaml';
}

/**
 * Gets a property's name as its row shows it: the name cell's own text, without its menu button or an open menu.
 * @param row The property's row.
 * @returns The name.
 */
export function nameOf(row: HTMLElement): string {
  const cell = row.querySelector('th');
  return cell === null ? '' : ownText(cell);
}

/**
 * Gets a single value as its cell shows it: the value as written, which a date drawn as a field keeps in
 * `data-value`, and empty for none.
 * @param cell The value's cell.
 * @returns The value.
 */
export function shownOf(cell: Element): string {
  const value = cell.querySelector<HTMLElement>('.markdown-properties-value');
  if (cell.querySelector('.markdown-properties-empty') !== null || value === null) {
    return '';
  }

  return value.dataset['value'] ?? value.textContent ?? '';
}

/**
 * Gets an element's own text, without the text of the controls in it, such as a pill's x.
 * @param element The element.
 * @returns The text of its text nodes.
 */
export function ownText(element: Element): string {
  return [...element.childNodes].map((node) => (node instanceof Text ? node.data : '')).join('');
}

/**
 * Notes a box to open once an edit's new map has redrawn the block.
 * @param view The editor.
 * @param property The property's name, as it will be written.
 * @param part Which box to open.
 */
export function openAfterRedraw(view: EditorView, property: string, part: PendingBox['part']): void {
  pending.set(view, { property, part, time: performance.now() });
}

/**
 * Takes the box to open again in a redrawn block, when its row is there and the edit is recent; otherwise leaves it
 * for a later redraw, until it is too old.
 * @param view The editor.
 * @param section The redrawn properties section.
 * @returns The row and the box to open, or `undefined` when there is none.
 */
export function takePending(
  view: EditorView,
  section: HTMLElement,
): { row: HTMLElement; part: PendingBox['part'] } | undefined {
  const box = pending.get(view);
  if (box === undefined || performance.now() - box.time > pendingLife) {
    pending.delete(view);
    return undefined;
  }

  const row = [...section.querySelectorAll<HTMLElement>('tr[data-name-range]')].find(
    (candidate) => nameOf(candidate) === box.property,
  );
  if (row === undefined) {
    return undefined;
  }

  pending.delete(view);
  return { row, part: box.part };
}
