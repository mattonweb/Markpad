// The formatting commands of the toolbar, the right-click menu and the shortcuts (PRD LIVE-7, EDIT-6). Each turns the
// editor state into a change of ordinary Markdown that touches only the characters it means to (LIVE-5), and applied
// twice takes the formatting off again. Plain functions over CodeMirror's state, so they test without a browser.
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import { type ChangeSpec, EditorSelection, type EditorState, type Line, type TransactionSpec } from '@codemirror/state';
/** The commands, by the name the host and the menu send. */
export type FormatCommand =
  | 'bold'
  | 'italic'
  | 'code'
  | 'heading1'
  | 'heading2'
  | 'heading3'
  | 'heading4'
  | 'heading5'
  | 'heading6'
  | 'paragraph'
  | 'bulletList'
  | 'numberedList'
  | 'taskList'
  | 'quote'
  | 'link'
  | 'table'
  | 'codeBlock';

/** Every command, for checking a name the host sent. */
export const formatCommands: readonly FormatCommand[] = [
  'bold',
  'italic',
  'code',
  'heading1',
  'heading2',
  'heading3',
  'heading4',
  'heading5',
  'heading6',
  'paragraph',
  'bulletList',
  'numberedList',
  'taskList',
  'quote',
  'link',
  'table',
  'codeBlock',
];

/** A list item's or quote's marker at the start of a line, after any indent. */
const listMarker = /^(\s*)([-*+] \[[ xX]\] |[-*+] |\d+[.)] )/;

/** A quote's marker. */
const quoteMarker = /^(\s*)> ?/;

/** A heading's marker. */
const headingMarker = /^#{1,6} /;

/** A format that marks whole lines: the family of markers a line can start with, and the marker of its own kind. */
interface LineFormat {
  readonly family: RegExp;
  readonly kind: RegExp;
}

/** The formats that mark whole lines. */
const lineFormats = {
  bulletList: { family: listMarker, kind: /^[-*+] $/ },
  numberedList: { family: listMarker, kind: /^\d+[.)] $/ },
  taskList: { family: listMarker, kind: /^[-*+] \[[ xX]\] $/ },
  quote: { family: quoteMarker, kind: /^> ?$/ },
} as const satisfies Record<string, LineFormat>;

/** The formats a toolbar button shows as on when the cursor is in them. */
export type ActiveFormat = 'bold' | 'italic' | 'code' | keyof typeof lineFormats;

/** The syntax nodes of the inline formats, with the format each is. */
const inlineFormats: ReadonlyMap<string, ActiveFormat> = new Map<string, ActiveFormat>([
  ['StrongEmphasis', 'bold'],
  ['Emphasis', 'italic'],
  ['InlineCode', 'code'],
]);

/** The most time finding the formats spends parsing up to the cursor before it settles for the tree it has. */
const parseMilliseconds = 50;

/** A new table's size: its columns, and its rows with the header row counted. */
export interface TableSize {
  readonly columns: number;
  readonly rows: number;
}

/** The size of a table the toolbar's size picker did not choose: two columns, a header and one row. */
const defaultTableSize: TableSize = { columns: 2, rows: 2 };

/** The most columns or rows a new table takes, as the toolbar's size picker offers. */
const largestTable = 8;

/**
 * Writes a new table: a header of `Column` cells, its delimiter row, and empty rows below.
 * @param size The table's size, each side kept within 1 and the largest the picker offers.
 * @returns The table's Markdown, ending with a line break.
 */
function tableTemplate(size: TableSize): string {
  const within = (count: number): number => Math.min(largestTable, Math.max(1, Math.trunc(count)));
  const row = (cell: string): string => `| ${Array<string>(within(size.columns)).fill(cell).join(' | ')} |\n`;
  return row('Column') + row('------') + row('      ').repeat(within(size.rows) - 1);
}

/**
 * Gets the heading level of the line the main cursor is on, which the toolbar's block format list shows.
 * @param state The editor state.
 * @returns The level, 1 to 6, or 0 when the line is not a heading.
 */
export function headingLevelAt(state: EditorState): number {
  const marker = headingMarker.exec(state.doc.lineAt(state.selection.main.head).text)?.[0];
  return marker === undefined ? 0 : marker.length - 1;
}

/**
 * Gets the formats the main cursor is in, which the toolbar shows as on. Bold, italic and code come from the Markdown
 * parse, so the cursor anywhere in `**two words**` is in bold. A line format is on when the cursor's line starts with
 * its marker, which is when its command would take the marker off.
 * @param state The editor state.
 * @returns The formats, each once.
 */
export function activeFormats(state: EditorState): ActiveFormat[] {
  const head = state.selection.main.head;
  const found = new Set<ActiveFormat>();
  const tree = ensureSyntaxTree(state, head, parseMilliseconds) ?? syntaxTree(state);
  const innermost = tree.resolveInner(head, -1);
  for (let node: typeof innermost | null = innermost; node !== null; node = node.parent) {
    const inline = inlineFormats.get(node.name);
    if (inline !== undefined) {
      found.add(inline);
    }
  }

  const text = state.doc.lineAt(head).text;
  for (const [name, lineFormat] of Object.entries(lineFormats)) {
    if (startsWith(text, lineFormat)) {
      found.add(name as ActiveFormat);
    }
  }

  return [...found];
}

/**
 * Tells whether a line starts with a line format's own marker, after any indent.
 * @param text The line's text.
 * @param lineFormat The format.
 * @returns Whether it does.
 */
function startsWith(text: string, lineFormat: LineFormat): boolean {
  const match = lineFormat.family.exec(text);
  return match !== null && lineFormat.kind.test(match[0].slice(match[1]?.length ?? 0));
}

/**
 * Gets the change a command makes.
 * @param state The editor state.
 * @param command The command.
 * @param size A new table's size, for the table command; two columns and one row below the header when not given.
 * @returns The change, or `null` when there is nothing to change.
 */
export function format(state: EditorState, command: FormatCommand, size = defaultTableSize): TransactionSpec | null {
  switch (command) {
    case 'bold':
      return toggleWrap(state, '**');
    case 'italic':
      return toggleWrap(state, '*');
    case 'code':
      return toggleWrap(state, '`');
    case 'paragraph':
      return setHeading(state, 0);
    case 'bulletList':
      return toggleLines(state, lineFormats.bulletList, () => '- ');
    case 'numberedList':
      return toggleLines(state, lineFormats.numberedList, (index) => `${index + 1}. `);
    case 'taskList':
      return toggleLines(state, lineFormats.taskList, () => '- [ ] ');
    case 'quote':
      return toggleLines(state, lineFormats.quote, () => '> ');
    case 'link':
      return wrapLink(state);
    case 'table':
      return insertBlock(state, tableTemplate(size), 2, 8);
    case 'codeBlock':
      return codeBlock(state);
    default:
      return setHeading(state, Number(command.slice('heading'.length)));
  }
}

/**
 * Counts how many of a character run up to a position, going left, or from it, going right.
 * @param state The editor state.
 * @param position The position.
 * @param character The character.
 * @param step -1 to go left, 1 to go right.
 * @returns The count.
 */
function runOf(state: EditorState, position: number, character: string, step: -1 | 1): number {
  let count = 0;
  let at = step < 0 ? position - 1 : position;
  while (at >= 0 && at < state.doc.length && state.sliceDoc(at, at + 1) === character) {
    count += 1;
    at += step;
  }

  return count;
}

/**
 * Tells whether a range sits between two markers of exactly that kind: `*` around `**bold**` is not italic, but three
 * on each side are bold and italic together.
 * @param state The editor state.
 * @param from Where the range starts.
 * @param to Where it ends.
 * @param marker The marker.
 * @returns Whether it does.
 */
function wrappedBy(state: EditorState, from: number, to: number, marker: string): boolean {
  const character = marker.charAt(0);
  const run = Math.min(runOf(state, from, character, -1), runOf(state, to, character, 1));
  return run === marker.length || (marker !== '`' && run === 3);
}

/**
 * Wraps each selection, or the word at the cursor, in a marker, or takes the marker off when it is already there.
 * With nothing to wrap it inserts a pair and puts the cursor between them.
 * @param state The editor state.
 * @param marker The marker, such as `**`.
 * @returns The change.
 */
function toggleWrap(state: EditorState, marker: string): TransactionSpec {
  const size = marker.length;
  return state.changeByRange((range) => {
    const word = range.empty ? state.wordAt(range.head) : null;
    const from = word?.from ?? range.from;
    const to = word?.to ?? range.to;
    if (from !== to && wrappedBy(state, from, to, marker)) {
      return {
        changes: [
          { from: from - size, to: from },
          { from: to, to: to + size },
        ],
        range: EditorSelection.range(range.anchor - size, range.head - size),
      };
    }

    return {
      changes: [
        { from, insert: marker },
        { from: to, insert: marker },
      ],
      range:
        from === to
          ? EditorSelection.cursor(from + size)
          : EditorSelection.range(range.anchor + size, range.head + size),
    };
  });
}

/**
 * Lists the lines the selection touches, each once.
 * @param state The editor state.
 * @returns The lines, in order.
 */
function selectedLines(state: EditorState): Line[] {
  const lines = new Map<number, Line>();
  for (const range of state.selection.ranges) {
    for (let number = state.doc.lineAt(range.from).number; number <= state.doc.lineAt(range.to).number; number++) {
      lines.set(number, state.doc.line(number));
    }
  }

  return [...lines.values()].sort((first, second) => first.number - second.number);
}

/**
 * Makes the lines the selection touches headings of a level, or plain paragraphs. Lines already at that level become
 * paragraphs.
 * @param state The editor state.
 * @param level The level, 1 to 6, or 0 for a paragraph.
 * @returns The change, or `null` when nothing changes.
 */
function setHeading(state: EditorState, level: number): TransactionSpec | null {
  const prefix = level > 0 ? '#'.repeat(level) + ' ' : '';
  const lines = selectedLines(state);
  const off = level > 0 && lines.every((line) => line.text.startsWith(prefix));
  const changes = lines
    .map((line) => ({ line, marker: headingMarker.exec(line.text)?.[0] ?? '' }))
    .map(({ line, marker }) => ({ from: line.from, to: line.from + marker.length, insert: off ? '' : prefix }))
    .filter((change) => state.sliceDoc(change.from, change.to) !== change.insert);
  return changes.length === 0 ? null : markLines(state, changes);
}

/**
 * Starts each line the selection touches with a marker, replacing another marker of the same family, or takes the
 * marker off when every line already has it.
 * @param state The editor state.
 * @param lineFormat The command's format: its family of markers, and its own marker.
 * @param markerFor Gives the marker for the line at an index.
 * @returns The change.
 */
function toggleLines(
  state: EditorState,
  lineFormat: LineFormat,
  markerFor: (index: number) => string,
): TransactionSpec {
  const lines = selectedLines(state);
  const found = lines.map((line) => lineFormat.family.exec(line.text));
  const off = lines.every((line) => startsWith(line.text, lineFormat));
  const changes = lines.map((line, index) => {
    const match = found[index];
    const indent = match?.[1]?.length ?? 0;
    const from = line.from + indent;
    const to = line.from + (match?.[0].length ?? indent);
    return { from, to, insert: off ? '' : markerFor(index) };
  });
  return markLines(state, changes);
}

/**
 * Gets the change that puts markers at the start of lines or takes them off, with a cursor where a marker goes in
 * moved after it, so the text typed next on an empty line follows its `# ` or `- `.
 * @param state The editor state.
 * @param changes The markers' changes.
 * @returns The change.
 */
function markLines(state: EditorState, changes: readonly ChangeSpec[]): TransactionSpec {
  const changeSet = state.changes(changes);
  return { changes: changeSet, selection: state.selection.map(changeSet, 1), scrollIntoView: true };
}

/**
 * Wraps the selection, or the word at the cursor, as a link's text, or inserts a link to fill in, and selects the
 * address to type.
 * @param state The editor state.
 * @returns The change.
 */
function wrapLink(state: EditorState): TransactionSpec {
  const range = state.selection.main;
  const word = range.empty ? state.wordAt(range.head) : null;
  const from = word?.from ?? range.from;
  const to = word?.to ?? range.to;
  const label = from === to ? 'link' : state.sliceDoc(from, to);
  const address = 'https://';
  const insert = `[${label}](${address})`;
  const start = from + label.length + 3;
  return { changes: { from, to, insert }, selection: EditorSelection.range(start, start + address.length) };
}

/**
 * Inserts a block on lines of its own after the cursor's line, with a blank line between it and any text, and
 * selects part of it. On an empty line it takes the line's place, after a blank line of its own when text is just
 * above, which would otherwise take a rule for a heading's underline or a table for its paragraph's lines.
 * @param state The editor state.
 * @param block The block, ending with a line break.
 * @param selectFrom Where the selection starts in the block.
 * @param selectTo Where it ends.
 * @returns The change.
 */
export function insertBlock(state: EditorState, block: string, selectFrom: number, selectTo: number): TransactionSpec {
  const line = state.doc.lineAt(state.selection.main.head);
  const before = separatorBefore(state, line);
  const at = line.length === 0 ? line.from : line.to;
  const start = at + before.length;
  return {
    changes: { from: at, insert: before + block },
    selection: EditorSelection.range(start + selectFrom, start + selectTo),
    scrollIntoView: true,
  };
}

/**
 * Gets what goes before a block inserted on a line: a blank line after a line of text, one line break on an empty
 * line just under text, and nothing on an empty line under a blank one or at the top.
 * @param state The editor state.
 * @param line The line.
 * @returns The line breaks.
 */
function separatorBefore(state: EditorState, line: Line): string {
  if (line.length > 0) {
    return '\n\n';
  }

  const above = line.number > 1 ? state.doc.line(line.number - 1).text : '';
  return above.trim() === '' ? '' : '\n';
}

/**
 * Fences the lines the selection touches as a code block, or inserts an empty one with the cursor inside.
 * @param state The editor state.
 * @returns The change.
 */
function codeBlock(state: EditorState): TransactionSpec {
  const range = state.selection.main;
  if (range.empty) {
    return insertBlock(state, '```\n\n```\n', 4, 4);
  }

  const first = state.doc.lineAt(range.from);
  const last = state.doc.lineAt(range.to);
  return {
    changes: [
      { from: first.from, insert: '```\n' },
      { from: last.to, insert: '\n```' },
    ],
    scrollIntoView: true,
  };
}
