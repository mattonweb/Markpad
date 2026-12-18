// Which words spell checking covers (PRD EDIT-15): words of prose, as a browser splits them, never code, addresses,
// front matter or Obsidian's syntax, which are not prose.
import { syntaxTree } from '@codemirror/language';
import type { EditorState } from '@codemirror/state';

/** A range of the document, by offsets. */
export interface TextRange {
  readonly from: number;
  readonly to: number;
}

/** A word to check, and where the document has it. */
export interface CheckedWord extends TextRange {
  readonly word: string;
}

/** The longest word checked, which the host also holds to. */
const longestWord = 100;

/** The syntax that is not prose: code, addresses, HTML and link labels. */
const uncheckedNodes = new Set([
  'FencedCode',
  'CodeBlock',
  'InlineCode',
  'URL',
  'Autolink',
  'HTMLBlock',
  'HTMLTag',
  'CommentBlock',
  'ProcessingInstructionBlock',
  'LinkLabel',
]);

/**
 * Obsidian's syntax and bare addresses, which the Markdown parser reads as text: wikilinks and embeds, math, tags,
 * block identifiers and web addresses.
 */
const uncheckedText = new RegExp(
  [
    String.raw`!?\[\[[^\]\n]*\]\]`,
    String.raw`\$\$[\s\S]*?\$\$`,
    String.raw`\$[^$\n]+\$`,
    String.raw`(?<![\p{L}\p{N}_])#[\p{L}\p{N}_/-]+`,
    String.raw`\^[\w-]+$`,
    String.raw`(?:https?:\/\/|www\.)\S+`,
  ].join('|'),
  'gmu',
);

/** Front matter at the very start of a document, between `---` or `+++` lines. */
const frontMatter = /^(---|\+\+\+)\r?\n[\s\S]*?\n\1[ \t]*(?:\r?\n|$)/;

/** A word: letters, with the marks that belong to them, and apostrophes between letters. */
const wordPattern = /[\p{L}\p{M}]+(?:['\u2019][\p{L}\p{M}]+)*/gu;

/** A digit or an underscore, which makes the letters beside it part of something that is not a word. */
const notWordNeighbour = /[\p{N}_]/u;

/**
 * Joins ranges that overlap.
 * @param sorted The ranges, sorted by where they start.
 * @returns The ranges, none overlapping.
 */
function joined(sorted: readonly TextRange[]): TextRange[] {
  const ranges: TextRange[] = [];
  for (const range of sorted) {
    const last = ranges.at(-1);
    if (last !== undefined && range.from <= last.to) {
      ranges[ranges.length - 1] = { from: last.from, to: Math.max(last.to, range.to) };
    } else {
      ranges.push(range);
    }
  }

  return ranges;
}

/**
 * Gets the ranges of a part of the document that are not checked, in order, with overlapping ones joined.
 * @param state The editor state.
 * @param from Where the part starts.
 * @param to Where it ends.
 * @returns The ranges.
 */
export function uncheckedRanges(state: EditorState, from: number, to: number): TextRange[] {
  const ranges: TextRange[] = [];
  const front = frontMatter.exec(state.sliceDoc(0, Math.min(state.doc.length, 100_000)));
  if (front !== null && front[0].length > from) {
    ranges.push({ from: 0, to: front[0].length });
  }

  syntaxTree(state).iterate({
    from,
    to,
    enter: (node) => {
      if (!uncheckedNodes.has(node.name)) {
        return true;
      }

      ranges.push({ from: node.from, to: node.to });
      return false;
    },
  });
  const start = state.doc.lineAt(from).from;
  for (const match of state.sliceDoc(start, state.doc.lineAt(to).to).matchAll(uncheckedText)) {
    ranges.push({ from: start + match.index, to: start + match.index + match[0].length });
  }

  return joined(ranges.sort((first, second) => first.from - second.from));
}

/**
 * Gets the words spell checking covers in a part of the document, in order. A word with a digit or an underscore
 * next to it is left out, as a browser leaves it, and so is a word in text that is not prose.
 * @param state The editor state.
 * @param from Where the part starts.
 * @param to Where it ends.
 * @returns The words.
 */
export function wordsIn(state: EditorState, from: number, to: number): CheckedWord[] {
  const start = state.doc.lineAt(from).from;
  const text = state.sliceDoc(start, state.doc.lineAt(to).to);
  const unchecked = uncheckedRanges(state, from, to);
  const words: CheckedWord[] = [];
  let next = 0;
  for (const match of text.matchAll(wordPattern)) {
    const word = match[0];
    const wordFrom = start + match.index;
    const wordTo = wordFrom + word.length;
    const neighbours = text.charAt(match.index - 1) + text.charAt(match.index + word.length);
    while ((unchecked[next]?.to ?? Infinity) <= wordFrom) {
      next += 1;
    }

    const covered = (unchecked[next]?.from ?? Infinity) < wordTo;
    if (!covered && word.length <= longestWord && !notWordNeighbour.test(neighbours)) {
      words.push({ from: wordFrom, to: wordTo, word });
    }
  }

  return words;
}

/**
 * Gets the word spell checking covers at a position, where the user right-clicked.
 * @param state The editor state.
 * @param position The position.
 * @returns The word, or `undefined` when there is none to check.
 */
export function wordToCheck(state: EditorState, position: number): CheckedWord | undefined {
  const line = state.doc.lineAt(position);
  return wordsIn(state, line.from, line.to).find((word) => word.from <= position && position <= word.to);
}
