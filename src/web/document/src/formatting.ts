// The formatting commands of the toolbar, the right-click menu and the shortcuts (PRD LIVE-7, EDIT-6). Each turns the
// editor state into a change of ordinary Markdown that touches only the characters it means to (LIVE-5), and applied
// twice takes the formatting off again. Plain functions over CodeMirror's state, so they test without a browser.
import { EditorSelection, type EditorState, type Line, type TransactionSpec } from '@codemirror/state';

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
  | 'image'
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
  'image',
  'table',
  'codeBlock',
];

/** A list item's or quote's marker at the start of a line, after any indent. */
const listMarker = /^(\s*)([-*+] \[[ xX]\] |[-*+] |\d+[.)] )/;

/** A quote's marker. */
const quoteMarker = /^(\s*)> ?/;

/** A heading's marker. */
const headingMarker = /^#{1,6} /;

/** The table a new table starts from. */
const tableTemplate = '| Column | Column |\n| ------ | ------ |\n|        |        |\n';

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
 * Gets the change a command makes.
 * @param state The editor state.
 * @param command The command.
 * @returns The change, or `null` when there is nothing to change.
 */
export function format(state: EditorState, command: FormatCommand): TransactionSpec | null {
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
      return toggleLines(state, listMarker, /^[-*+] $/, () => '- ');
    case 'numberedList':
      return toggleLines(state, listMarker, /^\d+[.)] $/, (index) => `${index + 1}. `);
    case 'taskList':
      return toggleLines(state, listMarker, /^[-*+] \[[ xX]\] $/, () => '- [ ] ');
    case 'quote':
      return toggleLines(state, quoteMarker, /^> ?$/, () => '> ');
    case 'link':
      return wrapLink(state, '[', 'link', 'https://');
    case 'image':
      return wrapLink(state, '![', 'image', 'image.png');
    case 'table':
      return insertBlock(state, tableTemplate, 2, 8);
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
  return changes.length === 0 ? null : { changes, scrollIntoView: true };
}

/**
 * Starts each line the selection touches with a marker, replacing another marker of the same family, or takes the
 * marker off when every line already has it.
 * @param state The editor state.
 * @param family Matches the family's markers, with the indent first.
 * @param kind Matches a marker of this command's kind, without its indent.
 * @param markerFor Gives the marker for the line at an index.
 * @returns The change.
 */
function toggleLines(
  state: EditorState,
  family: RegExp,
  kind: RegExp,
  markerFor: (index: number) => string,
): TransactionSpec {
  const lines = selectedLines(state);
  const found = lines.map((line) => family.exec(line.text));
  const off = found.every((match) => match !== null && kind.test(match[0].slice(match[1]?.length ?? 0)));
  const changes = lines.map((line, index) => {
    const match = found[index];
    const indent = match?.[1]?.length ?? 0;
    const from = line.from + indent;
    const to = line.from + (match?.[0].length ?? indent);
    return { from, to, insert: off ? '' : markerFor(index) };
  });
  return { changes, scrollIntoView: true };
}

/**
 * Wraps the selection, or the word at the cursor, as a link's or an image's text, and selects the address to type.
 * @param state The editor state.
 * @param open The opening, `[` or `![`.
 * @param placeholder The text when there is none to wrap.
 * @param address The address to select.
 * @returns The change.
 */
function wrapLink(state: EditorState, open: string, placeholder: string, address: string): TransactionSpec {
  const range = state.selection.main;
  const word = range.empty ? state.wordAt(range.head) : null;
  const from = word?.from ?? range.from;
  const to = word?.to ?? range.to;
  const label = from === to ? placeholder : state.sliceDoc(from, to);
  const insert = `${open}${label}](${address})`;
  const start = from + open.length + label.length + 2;
  return { changes: { from, to, insert }, selection: EditorSelection.range(start, start + address.length) };
}

/**
 * Inserts a block on lines of its own after the cursor's line, with a blank line between it and any text, and
 * selects part of it.
 * @param state The editor state.
 * @param block The block, ending with a line break.
 * @param selectFrom Where the selection starts in the block.
 * @param selectTo Where it ends.
 * @returns The change.
 */
function insertBlock(state: EditorState, block: string, selectFrom: number, selectTo: number): TransactionSpec {
  const line = state.doc.lineAt(state.selection.main.head);
  const before = line.length === 0 ? '' : '\n\n';
  const at = line.length === 0 ? line.from : line.to;
  const start = at + before.length;
  return {
    changes: { from: at, insert: before + block },
    selection: EditorSelection.range(start + selectFrom, start + selectTo),
    scrollIntoView: true,
  };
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
