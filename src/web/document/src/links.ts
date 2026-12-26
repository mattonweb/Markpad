// The small box under the link at the cursor, after Quill's link tooltip (docs/SDD.md section 12.6). It shows the
// link's address, with Open, which follows the link as Ctrl+click does, Edit, which changes the address in the box,
// and Remove, which keeps the link's text and drops the rest. It works on the Markdown the editor parses: an inline
// link, `[text](address)`, or an autolink, `<address>`; an image or a reference link gets no box.
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import { StateField, type EditorState, type Extension, type TransactionSpec } from '@codemirror/state';
import { EditorView, showTooltip, type Tooltip } from '@codemirror/view';
import { selectedTable } from './previewState';

/** A link in the text, by its offsets. */
export interface LinkAt {
  /** Where the whole link starts. */
  readonly from: number;

  /** Where the whole link ends. */
  readonly to: number;

  /** Where the text it shows starts: inside the brackets, or the address of an autolink. */
  readonly textFrom: number;

  /** Where the text it shows ends. */
  readonly textTo: number;

  /** Where its address starts, angle brackets and all. */
  readonly addressFrom: number;

  /** Where its address ends. */
  readonly addressTo: number;
}

/** The syntax nodes that are links. */
const linkNodes = new Set(['Link', 'Autolink']);

/** The most time finding the link spends parsing up to the cursor before it settles for the tree it has. */
const parseMilliseconds = 50;

/**
 * Finds the link the main cursor is in, touching either end included. A selection gets no link, so selecting text
 * does not make the box come and go.
 * @param state The editor state.
 * @returns The link, or `undefined` when the cursor is not in one with an address.
 */
export function linkAt(state: EditorState): LinkAt | undefined {
  const range = state.selection.main;
  if (!range.empty) {
    return undefined;
  }

  const tree = ensureSyntaxTree(state, range.head, parseMilliseconds) ?? syntaxTree(state);
  const innermost = tree.resolveInner(range.head, -1);
  let node: typeof innermost | null = innermost;
  while (node !== null && !linkNodes.has(node.name)) {
    node = node.parent;
  }

  const address = node?.getChild('URL');
  if (node === null || address === null || address === undefined) {
    return undefined;
  }

  const marks = node.getChildren('LinkMark');
  const autolink = node.name === 'Autolink';
  return {
    from: node.from,
    to: node.to,
    textFrom: autolink ? address.from : (marks[0]?.to ?? node.from),
    textTo: autolink ? address.to : (marks[1]?.from ?? node.from),
    addressFrom: address.from,
    addressTo: address.to,
  };
}

/**
 * Reads a link's address as it would be followed, without the angle brackets a destination with spaces has.
 * @param state The editor state.
 * @param link The link.
 * @returns The address.
 */
export function addressOf(state: EditorState, link: LinkAt): string {
  const written = state.sliceDoc(link.addressFrom, link.addressTo);
  return written.startsWith('<') && written.endsWith('>') ? written.slice(1, -1) : written;
}

/**
 * Changes a link's address, in angle brackets when it holds a space or a parenthesis, which would end it otherwise.
 * @param link The link.
 * @param address The new address.
 * @returns The change, which leaves the cursor at the end of the link.
 */
export function setAddress(link: LinkAt, address: string): TransactionSpec {
  const trimmed = address.trim();
  const insert = /[\s()]/.test(trimmed) ? `<${trimmed.replace(/[<>]/g, '')}>` : trimmed;
  const end = link.to - (link.addressTo - link.addressFrom) + insert.length;
  return { changes: { from: link.addressFrom, to: link.addressTo, insert }, selection: { anchor: end } };
}

/**
 * Takes a link out and keeps its text.
 * @param state The editor state.
 * @param link The link.
 * @returns The change, which leaves the cursor at the end of the text.
 */
export function removeLink(state: EditorState, link: LinkAt): TransactionSpec {
  const insert = state.sliceDoc(link.textFrom, link.textTo);
  return { changes: { from: link.from, to: link.to, insert }, selection: { anchor: link.from + insert.length } };
}

/**
 * Makes a button for the box that acts without taking the focus from the editor, so the cursor and the box stay.
 * @param label The button's text.
 * @param act What it does.
 * @returns The button.
 */
function button(label: string, act: () => void): HTMLButtonElement {
  const element = document.createElement('button');
  element.type = 'button';
  element.textContent = label;
  element.addEventListener('mousedown', (event) => event.preventDefault());
  element.addEventListener('click', act);
  return element;
}

/**
 * Fills the box with the address and its three buttons.
 * @param box The box.
 * @param view The editor.
 * @param link The link.
 * @param follow Follows an address.
 */
function showAddress(box: HTMLElement, view: EditorView, link: LinkAt, follow: (href: string) => void): void {
  const address = addressOf(view.state, link);
  const text = document.createElement('span');
  text.className = 'cm-link-box-address';
  text.textContent = address;
  text.title = address;
  box.replaceChildren(
    text,
    button('Open', () => follow(address)),
    button('Edit', () => editAddress(box, view, link, follow)),
    button('Remove', () => view.dispatch({ ...removeLink(view.state, link), userEvent: 'input.format' })),
  );
}

/**
 * Turns the box into a field for the address. Enter or Save changes it, and Escape goes back to the editor unchanged.
 * @param box The box.
 * @param view The editor.
 * @param link The link.
 * @param follow Follows an address, for when the box shows the address again.
 */
function editAddress(box: HTMLElement, view: EditorView, link: LinkAt, follow: (href: string) => void): void {
  const field = document.createElement('input');
  field.type = 'text';
  field.value = addressOf(view.state, link);
  field.setAttribute('aria-label', 'Link address');
  const save = (): void => {
    view.dispatch({ ...setAddress(link, field.value), userEvent: 'input.format' });
    view.focus();
  };
  field.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') {
      event.preventDefault();
      save();
    } else if (event.key === 'Escape') {
      event.preventDefault();
      showAddress(box, view, link, follow);
      view.focus();
    }
  });
  box.replaceChildren(field, button('Save', save));
  field.focus();
  field.select();
}

/**
 * Tells whether two links sit at the same offsets, so the box already open for one serves the other.
 * @param first One link.
 * @param second The other.
 * @returns Whether they do.
 */
function sameLink(first: LinkAt, second: LinkAt): boolean {
  return first.from === second.from && first.to === second.to && first.addressTo === second.addressTo;
}

/**
 * Gets the link box: a tooltip under the link at the cursor, kept while the cursor stays in the same link so that an
 * address being edited in it is not lost.
 * @param follow Follows a link's address, as Ctrl+click does.
 * @returns The extension.
 */
export function linkBox(follow: (href: string) => void): Extension {
  const create = (link: LinkAt): Tooltip => ({
    pos: link.from,
    above: false,
    create: (view) => {
      const dom = document.createElement('div');
      dom.className = 'cm-link-box';
      showAddress(dom, view, link, follow);
      return { dom };
    },
  });
  const open = new WeakMap<Tooltip, LinkAt>();
  const boxFor = (state: EditorState, shown: Tooltip | null): Tooltip | null => {
    // In a table's cell the text is in a box over the drawn table, so a link there has no place to hang from.
    const link = selectedTable(state) === undefined ? linkAt(state) : undefined;
    const shownLink = shown === null ? undefined : open.get(shown);
    if (link === undefined) {
      return null;
    }

    if (shown !== null && shownLink !== undefined && sameLink(shownLink, link)) {
      return shown;
    }

    const tooltip = create(link);
    open.set(tooltip, link);
    return tooltip;
  };
  return StateField.define<Tooltip | null>({
    create: (state) => boxFor(state, null),
    update: (shown, transaction) =>
      transaction.docChanged || transaction.selection !== undefined ? boxFor(transaction.state, shown) : shown,
    provide: (field) => showTooltip.from(field),
  });
}
