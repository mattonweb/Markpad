// The formatting and table commands' keys and right-click menu, and markers typed over a selection, which Live
// Preview and Source modes share (PRD EDIT-6, EDIT-12, LIVE-7, LIVE-8).
import { type Extension, Prec } from '@codemirror/state';
import { EditorView, keymap } from '@codemirror/view';
import { format, type FormatCommand, type TableSize } from './formatting';
import { markerInput } from './markers';
import { type MenuItem, openMenu } from './menu';
import { selectedTable } from './previewState';
import { spellChecked, spellingItems, type SpellingHost, spellingSource } from './spelling';
import { wordToCheck } from './spellingWords';
import { pressTable, toggleTableSource } from './tablePress';
import { inTable, tableCommand, type TableCommand } from './tables';
import { cellBoxClass } from './tableWidget';

/** The commands that format text within a line, the ones a table's cell can hold. */
const cellCommands: ReadonlySet<string> = new Set(['bold', 'italic', 'code', 'link'] satisfies FormatCommand[]);

/**
 * Gives the editor the focus after a command, unless a table's cell has it. Taking it from the cell would close its box
 * and open it again, and while the box is closed the browser can move the cursor out of the table.
 * @param view The editor.
 */
function focusText(view: EditorView): void {
  if (view.root.activeElement?.classList.contains(cellBoxClass) !== true) {
    view.focus();
  }
}

/**
 * Runs a formatting command on an editor. In a table's cell edited in place, one that makes a block does nothing,
 * since its marker would break the table's row (PRD LIVE-13).
 * @param view The editor.
 * @param command The command.
 * @param size A new table's size, for the table command, when the toolbar's size picker chose one.
 * @returns Whether it changed anything.
 */
export function runFormat(view: EditorView, command: FormatCommand, size?: TableSize): boolean {
  const applies = selectedTable(view.state) === undefined || cellCommands.has(command);
  const spec = applies ? format(view.state, command, size) : null;
  if (spec !== null) {
    view.dispatch(view.state.update(spec, { userEvent: 'input.format' }));
  }

  focusText(view);
  return spec !== null;
}

/**
 * Runs a table command on an editor.
 * @param view The editor.
 * @param command The command.
 * @returns Whether the cursor was in a table where the command applies; if not, the key goes to the next binding.
 */
function runTable(view: EditorView, command: TableCommand): boolean {
  const spec = tableCommand(view.state, command);
  if (spec === null) {
    return false;
  }

  view.dispatch(view.state.update(spec, { userEvent: 'input.table' }));
  focusText(view);
  return true;
}

/** The formatting shortcuts, in Live Preview and Source modes (PRD EDIT-6). */
const formatKeymap = keymap.of(
  (
    [
      ['Mod-b', 'bold'],
      ['Mod-i', 'italic'],
      ['Mod-`', 'code'],
      ['Mod-k', 'link'],
      ['Mod-1', 'heading1'],
      ['Mod-2', 'heading2'],
      ['Mod-3', 'heading3'],
      ['Mod-4', 'heading4'],
      ['Mod-5', 'heading5'],
      ['Mod-6', 'heading6'],
      ['Mod-0', 'paragraph'],
      ['Mod-Shift-8', 'bulletList'],
      ['Mod-Shift-7', 'numberedList'],
      ['Mod-Shift-9', 'taskList'],
      ['Mod-Shift-q', 'quote'],
      ['Mod-Alt-c', 'codeBlock'],
    ] as const
  ).map(([key, command]) => ({ key, run: (view: EditorView) => runFormat(view, command) })),
);

/** Tab and Shift+Tab move between a table's cells; anywhere else they indent and outdent (PRD LIVE-8, EDIT-7).
 * Ctrl+/ switches a table between its cells and its source (PRD LIVE-13). */
const tableKeymap = keymap.of([
  { key: 'Tab', run: (view) => runTable(view, 'nextCell') },
  { key: 'Shift-Tab', run: (view) => runTable(view, 'previousCell') },
  { key: 'Mod-/', run: toggleTableSource },
]);

/** The formatting menu's commands: the formatting commands, and Image, which the host answers with a file dialog. */
type MenuCommand = FormatCommand | 'image';

/** The formatting menu's items in order, with their labels; a `null` separates groups. */
const formatItems: readonly ([MenuCommand, string] | null)[] = [
  ['bold', 'Bold'],
  ['italic', 'Italic'],
  ['code', 'Inline code'],
  null,
  ['heading1', 'Heading 1'],
  ['heading2', 'Heading 2'],
  ['heading3', 'Heading 3'],
  ['paragraph', 'Paragraph'],
  null,
  ['bulletList', 'Bullet list'],
  ['numberedList', 'Numbered list'],
  ['taskList', 'Task list'],
  ['quote', 'Quote'],
  null,
  ['link', 'Link'],
  ['image', 'Image'],
  ['table', 'Table'],
  ['codeBlock', 'Code block'],
];

/** The table's items, shown first while the cursor is in a table: Row and Column open submenus. */
const tableItems: readonly [string, readonly ([TableCommand, string] | null)[]][] = [
  [
    'Row',
    [
      ['addRowAbove', 'Add row above'],
      ['addRow', 'Add row below'],
      ['removeRow', 'Remove row'],
    ],
  ],
  [
    'Column',
    [
      ['addColumnLeft', 'Add column left'],
      ['addColumn', 'Add column right'],
      ['removeColumn', 'Remove column'],
      null,
      ['alignLeft', 'Align left'],
      ['alignCenter', 'Align center'],
      ['alignRight', 'Align right'],
    ],
  ],
];

/**
 * Runs one of the formatting menu's commands.
 * @param view The editor.
 * @param command The command.
 * @param pickImage Asks the host for an image to insert.
 */
function runMenuCommand(view: EditorView, command: MenuCommand, pickImage: () => void): void {
  if (command === 'image') {
    pickImage();
  } else {
    runFormat(view, command);
  }
}

/**
 * Builds the right-click menu's items for where the cursor is.
 * @param view The editor.
 * @param pickImage Asks the host for an image to insert.
 * @returns The items.
 */
function menuItems(view: EditorView, pickImage: () => void): MenuItem[] {
  const drawn = selectedTable(view.state) !== undefined;
  const items: MenuItem[] = formatItems
    .filter((item) => !drawn || (item !== null && cellCommands.has(item[0])))
    .map((item) => (item === null ? null : { label: item[1], run: () => runMenuCommand(view, item[0], pickImage) }));
  if (!inTable(view.state)) {
    return items;
  }

  const command = (item: [TableCommand, string] | null): MenuItem =>
    item === null ? null : { label: item[1], run: () => void runTable(view, item[0]) };
  const table: MenuItem[] = tableItems.map(([label, commands]) => ({ label, items: commands.map(command) }));
  const deleteTable = { label: 'Delete table', run: () => void runTable(view, 'deleteTable') };
  const source = { label: 'Show table source', run: () => void toggleTableSource(view) };
  return [...table, deleteTable, ...(drawn ? [source] : []), null, ...items];
}

/**
 * Tells whether an event is on a drawn table or a cell's box.
 * @param event The event.
 * @returns Whether it is.
 */
function onDrawnTable(event: Event): event is Event & { readonly target: Element } {
  return event.target instanceof Element && event.target.closest('.cm-lp-table') !== null;
}

/**
 * Moves the cursor to where the user right-clicked, unless the click is inside the selection, so the menu's commands
 * act on what was clicked: in a drawn table, the cell.
 * @param event The right-click.
 * @param view The editor.
 */
function placeCursor(event: MouseEvent, view: EditorView): void {
  if (onDrawnTable(event)) {
    pressTable(event, event.target, view);
    return;
  }

  const position = view.posAtCoords({ x: event.clientX, y: event.clientY });
  const ranges = view.state.selection.ranges;
  if (position !== null && !ranges.some((range) => range.from <= position && position <= range.to)) {
    view.dispatch({ selection: { anchor: position } });
  }
}

/**
 * Opens the right-click menu. On a misspelled word, when the editor checks spelling, the host's suggestions and Add to
 * dictionary head it (PRD EDIT-15); the menu waits for the host's answer, which comes at once.
 * @param event The right-click.
 * @param view The editor.
 * @param items The menu's own items.
 * @param spelling Answers for the word and adds it to the dictionary.
 */
function openEditorMenu(event: MouseEvent, view: EditorView, items: MenuItem[], spelling: SpellingHost): void {
  const position = onDrawnTable(event) ? null : view.posAtCoords({ x: event.clientX, y: event.clientY });
  const target = position !== null && view.state.facet(spellChecked) ? wordToCheck(view.state, position) : undefined;
  if (target === undefined) {
    openMenu(event, items);
    return;
  }

  void spelling.adviseSpelling(target.word).then((answer) => {
    openMenu(event, [...spellingItems(view, target, answer, spelling), ...items]);
  });
}

/**
 * Gets the formatting and table shortcuts, the right-click menu and the markers that wrap a selection, in Live
 * Preview and Source modes (PRD LIVE-7, EDIT-12).
 * The shortcuts come before CodeMirror's own keys, whose Ctrl+I would otherwise select the enclosing syntax and whose
 * Tab would indent.
 * @param pickImage Asks the host for an image to insert, for the menu's Image item.
 * @param spelling Gets what checks words, answers for a misspelled one and adds it to the dictionary.
 * @returns The extension.
 */
export function formatBindings(pickImage: () => void, spelling: () => SpellingHost): Extension {
  const formatMenu = EditorView.domEventHandlers({
    contextmenu: (event, view) => {
      event.preventDefault();
      placeCursor(event, view);
      openEditorMenu(event, view, menuItems(view, pickImage), spelling());
      return true;
    },
  });
  return [Prec.high(formatKeymap), Prec.high(tableKeymap), formatMenu, markerInput(), spellingSource.of(spelling)];
}
