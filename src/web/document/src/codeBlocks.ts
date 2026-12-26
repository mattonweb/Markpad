// Code blocks in Live Preview, edited where they are (PRD LIVE-14). A code block's text already is its source, so it
// stays the editor's own text, in the box Read mode draws around it, rather than a widget. Its fence lines, and the
// spaces that only place it in the note, show while the selection is in the block. codeColors.ts colors it and
// codeCopy.ts has its Copy button.
import { type ChangeDesc, type EditorState, type Extension, type Range, StateEffect, StateField, type Text } from '@codemirror/state';
import { Decoration, type DecorationSet, EditorView } from '@codemirror/view';
import { CopyWidget, EdgeWidget } from './codeCopy';
import type { TextRange } from './tableCells';

/** A code block, over the whole of its lines. */
export interface CodeBlock extends TextRange {
  /** The language its fence names, in lower case. */
  readonly language: string | undefined;

  /** Whether it is between fences, rather than indented. */
  readonly fenced: boolean;

  /** How many spaces start its lines only to place it: in a list item, or as an indented block. */
  readonly indent: number;
}

/** The lines of a code block, by number. */
interface CodeLines {
  readonly first: number;
  readonly last: number;

  /** Whether the last line is the fence that closes it. */
  readonly closed: boolean;

  /** The last line Read mode draws: not the empty one a fence with no closing fence can end on. */
  readonly drawn: number;
}

/** Replaces the code blocks with a new map's. */
export const setCodeBlocks = StateEffect.define<readonly CodeBlock[]>();

/** The start of a code block's HTML: the classes of its `code` element, and its first line. */
const codeHtml = /^<pre[^>]*><code(?: class="([^"]*)")?>([^\n]*)/;

/** A line that opens or closes a fence, and its markers. */
const fence = /^[ \t]*(`{3,}|~{3,})/;

/** The languages drawn as something other than code, whose source still shows on a click. */
const drawnLanguages = ['math', 'mermaid'];

/**
 * Counts the spaces and tabs a line starts with.
 * @param line The line.
 * @returns How many there are.
 */
function indentOf(line: string): number {
  return /^[ \t]*/.exec(line)?.[0].length ?? 0;
}

/**
 * Reads a code block from the block widget the host made of it.
 * @param html The widget's HTML.
 * @param source The text the widget stands for.
 * @param from Where that text starts.
 * @returns The block, or `undefined` for a widget that is not code, math and diagrams among them.
 */
export function codeBlockOf(html: string, source: string, from: number): CodeBlock | undefined {
  const code = codeHtml.exec(html);
  const language = /(?:^|\s)language-(\S+)/.exec(code?.[1] ?? '')?.[1]?.toLowerCase();
  if (code === null || drawnLanguages.includes(language ?? '')) {
    return undefined;
  }

  const opening = source.split('\n', 1)[0] ?? '';
  const drawn = code[2] ?? '';
  // An indented block's first line is drawn; a fence is not, even when the code itself holds one.
  const fenced = fence.test(opening) && drawn !== opening.trimStart();
  const text = fenced ? source : source.trimEnd();
  const indent = fenced ? indentOf(opening) : Math.max(0, indentOf(opening) - indentOf(drawn));
  return { from, to: from + text.length, language, fenced, indent };
}

/**
 * Takes the empty line at the end of the text into a fence not closed yet, where the next line of code is typed. The
 * host's block ends before it.
 * @param doc The text.
 * @param block The block.
 * @returns The block, longer or as it was.
 */
export function withLastLine(doc: Text, block: CodeBlock): CodeBlock {
  const open = block.fenced && !linesOf(doc, block).closed;
  return open && block.to + 1 === doc.length ? { ...block, to: doc.length } : block;
}

/**
 * Finds a block's lines in the text as it stands.
 * @param doc The text.
 * @param block The block.
 * @returns Its lines.
 */
function linesOf(doc: Text, block: CodeBlock): CodeLines {
  const first = doc.lineAt(block.from);
  const last = doc.lineAt(block.to);
  const opening = fence.exec(first.text)?.[1] ?? '';
  const closing = fence.exec(last.text);
  const closed =
    block.fenced &&
    last.number > first.number &&
    closing !== null &&
    (closing[1] ?? '').startsWith(opening) &&
    last.text.slice(closing[0].length).trim() === '';
  const empty = block.fenced && !closed && last.number > first.number && last.length === 0;
  return { first: first.number, last: last.number, closed, drawn: empty ? last.number - 1 : last.number };
}

/**
 * Lists where a block's code is: each of its lines without its fences and without the spaces that only place it.
 * @param doc The text.
 * @param block The block.
 * @returns The lines' ranges.
 */
export function codeRanges(doc: Text, block: CodeBlock): TextRange[] {
  const { first, closed, drawn } = linesOf(doc, block);
  const ranges: TextRange[] = [];
  for (let number = block.fenced ? first + 1 : first; number <= (closed ? drawn - 1 : drawn); number += 1) {
    const line = doc.line(number);
    ranges.push({ from: line.from + Math.min(block.indent, indentOf(line.text)), to: line.to });
  }

  return ranges;
}

/**
 * Reads a block's code, as Read mode shows and copies it.
 * @param doc The text.
 * @param block The block.
 * @returns The code.
 */
export function codeText(doc: Text, block: CodeBlock): string {
  return codeRanges(doc, block)
    .map(({ from, to }) => doc.sliceString(from, to))
    .join('\n');
}

/**
 * Tells whether the selection is in a block, so its fences show.
 * @param state The editor state.
 * @param block The block.
 * @returns Whether any part of the selection touches its lines.
 */
function isTouched(state: EditorState, block: CodeBlock): boolean {
  return state.selection.ranges.some((range) => range.from <= block.to && range.to >= block.from);
}

/**
 * Draws one block: the box on its lines, and while the selection is elsewhere its fences as the box's edges.
 * @param state The editor state.
 * @param block The block.
 * @returns The decorations, in order.
 */
function drawBlock(state: EditorState, block: CodeBlock): Range<Decoration>[] {
  const { doc } = state;
  const { first, last: end, closed, drawn: drawnEnd } = linesOf(doc, block);
  const touched = isTouched(state, block);
  const last = touched ? end : drawnEnd;
  const drawn: Range<Decoration>[] = [];
  for (let number = first; number <= last; number += 1) {
    const line = doc.line(number);
    const opens = block.fenced && number === first;
    const closes = closed && number === last;
    if ((opens || closes) && !touched) {
      const edge = closes ? 'bottom' : first === last ? 'only' : 'top';
      drawn.push(Decoration.replace({ widget: new EdgeWidget(edge), block: true }).range(line.from, line.to));
      continue;
    }

    const classes = ['cm-lp-codeline'];
    if (opens || closes) {
      classes.push('cm-lp-codefence');
    }

    if (number === first) {
      classes.push('cm-lp-codetop');
    }

    if (number === last) {
      classes.push('cm-lp-codebottom');
    }

    drawn.push(Decoration.line({ class: classes.join(' ') }).range(line.from));
    const indent = Math.min(block.indent, indentOf(line.text));
    if (indent > 0 && !touched) {
      drawn.push(Decoration.replace({}).range(line.from, line.from + indent));
    }

    if (number === first) {
      drawn.push(Decoration.widget({ widget: new CopyWidget(), side: 1 }).range(line.to));
    }
  }

  return drawn;
}

/**
 * Follows a block through an edit, over whole lines still. A line added after a closing fence is not the block's; one
 * added at the end of a block with none is.
 * @param block The block.
 * @param before The text before the edit.
 * @param after The text after it.
 * @param changes The edit.
 * @returns The block, or `undefined` when the edit removed it.
 */
function follow(block: CodeBlock, before: Text, after: Text, changes: ChangeDesc): CodeBlock | undefined {
  const from = changes.mapPos(block.from, 1);
  const to = changes.mapPos(block.to, linesOf(before, block).closed ? -1 : 1);
  return from < to ? { ...block, from: after.lineAt(from).from, to: after.lineAt(to).to } : undefined;
}

/** Holds the newest map's code blocks and follows them through each edit, so a new line is in its box at once. */
const codeField = StateField.define<readonly CodeBlock[]>({
  create: () => [],
  update(blocks, transaction) {
    const next = transaction.effects.find((effect) => effect.is(setCodeBlocks));
    if (next?.is(setCodeBlocks) === true) {
      return next.value;
    }

    if (!transaction.docChanged || blocks.length === 0) {
      return blocks;
    }

    const { startState, newDoc, changes } = transaction;
    return blocks.flatMap((block) => follow(block, startState.doc, newDoc, changes) ?? []);
  },
});

/**
 * Lists the code blocks Live Preview draws.
 * @param state The editor state.
 * @returns The blocks, in order; none outside Live Preview.
 */
export function codeBlocks(state: EditorState): readonly CodeBlock[] {
  return state.field(codeField, false) ?? [];
}

/**
 * Finds the code block at a position.
 * @param state The editor state.
 * @param position The position.
 * @returns The block, or `undefined`.
 */
export function codeBlockAt(state: EditorState, position: number): CodeBlock | undefined {
  return codeBlocks(state).find((block) => block.from <= position && position <= block.to);
}

/**
 * Draws every code block.
 * @param state The editor state.
 * @returns The decorations.
 */
function drawBlocks(state: EditorState): DecorationSet {
  return Decoration.set(codeBlocks(state).flatMap((block) => drawBlock(state, block)), true);
}

/**
 * Gets the extension that holds the code blocks and draws their boxes.
 * @returns The extension.
 */
export function codeBoxes(): Extension {
  return [codeField, EditorView.decorations.compute([codeField, 'doc', 'selection'], drawBlocks)];
}
