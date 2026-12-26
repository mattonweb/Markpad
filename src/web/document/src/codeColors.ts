// Syntax colors for the code blocks Live Preview draws: highlight.js's, through the render package, so a block has the
// colors Read mode gives it (PRD LIVE-6), and keeps them as it is typed in (PRD LIVE-14).
import type { ColorCode } from '@markpad/render';
import { type EditorState, type Extension, type Range, StateEffect } from '@codemirror/state';
import { Decoration, type DecorationSet, type EditorView, ViewPlugin, type ViewUpdate } from '@codemirror/view';
import { type CodeBlock, codeBlocks, codeRanges } from './codeBlocks';
import { caught } from './errors';

/** The longest block colored, in characters: it is colored again on every key typed in it. */
const longestColored = 50_000;

/** Colors the blocks again once highlight.js has loaded. */
const colorsLoaded = StateEffect.define<null>();

/** One block's colors, against its code. */
type Colors = ReturnType<ColorCode>;

/**
 * Colors one block's text.
 * @param state The editor state.
 * @param block The block.
 * @param colorsOf Gets the colors of its code.
 * @returns The marks, in the text.
 */
export function colorBlock(
  state: EditorState,
  block: CodeBlock,
  colorsOf: (code: string, language: string) => Colors,
): Range<Decoration>[] {
  if (block.language === undefined || block.to - block.from > longestColored) {
    return [];
  }

  const lines = codeRanges(state.doc, block);
  const code = lines.map(({ from, to }) => state.sliceDoc(from, to)).join('\n');
  const starts: number[] = [];
  let length = 0;
  for (const { from, to } of lines) {
    starts.push(length);
    length += to - from + 1;
  }

  return colorsOf(code, block.language).flatMap(({ from, to, className }) => {
    // A color over several lines is a mark on each, so none covers the spaces before a line's code.
    const mark = Decoration.mark({ class: className });
    const first = Math.max(0, starts.findLastIndex((start) => start <= from));
    const marks: Range<Decoration>[] = [];
    for (let index = first; index < lines.length && (starts[index] ?? 0) < to; index += 1) {
      const line = lines[index] as { from: number; to: number };
      const start = line.from + Math.max(0, from - (starts[index] ?? 0));
      const end = Math.min(line.to, line.from + to - (starts[index] ?? 0));
      if (start < end) {
        marks.push(mark.range(start, end));
      }
    }

    return marks;
  });
}

/** Colors the code blocks, again whenever one of them changes. */
class CodeColoring {
  /** The colors. */
  decorations: DecorationSet = Decoration.none;

  private colorer: ColorCode | undefined;
  private loading = false;
  private closed = false;

  /** The colors of the blocks drawn last, by language and code, so only a block that changed is colored again. */
  private known = new Map<string, Colors>();

  /**
   * Colors the blocks the editor starts with.
   * @param view The editor.
   * @param load Loads highlight.js.
   */
  constructor(
    private readonly view: EditorView,
    private readonly load: () => Promise<ColorCode>,
  ) {
    this.color(view.state);
  }

  /**
   * Colors the blocks again after an edit or a new map.
   * @param update The update.
   */
  update(update: ViewUpdate): void {
    const loaded = update.transactions.some((one) => one.effects.some((effect) => effect.is(colorsLoaded)));
    if (loaded || update.docChanged || codeBlocks(update.startState) !== codeBlocks(update.state)) {
      this.color(update.state);
    }
  }

  /** Notes that the editor shows another tab, so colors that load late are not drawn. */
  destroy(): void {
    this.closed = true;
  }

  /**
   * Colors the blocks that name a language, or loads highlight.js first.
   * @param state The editor state.
   */
  private color(state: EditorState): void {
    const blocks = codeBlocks(state).filter((block) => block.language !== undefined);
    const { colorer, known } = this;
    if (colorer === undefined) {
      if (blocks.length > 0 && !this.loading) {
        this.loadColorer();
      }

      return;
    }

    const kept = new Map<string, Colors>();
    const colorsOf = (code: string, language: string): Colors => {
      const key = language + '\n' + code;
      const colors = known.get(key) ?? colorer(code, language);
      kept.set(key, colors);
      return colors;
    };
    this.decorations = Decoration.set(blocks.flatMap((block) => colorBlock(state, block, colorsOf)), true);
    this.known = kept;
  }

  /** Loads highlight.js, then colors the blocks. */
  private loadColorer(): void {
    this.loading = true;
    this.load().then(
      (colorer) => {
        this.colorer = colorer;
        if (!this.closed) {
          this.view.dispatch({ effects: colorsLoaded.of(null) });
        }
      },
      (error: unknown) => caught('loading the code colors', error),
    );
  }
}

/**
 * Gets the extension that colors the code blocks.
 * @param load Loads highlight.js, the first time a block names a language.
 * @returns The extension.
 */
export function codeColors(load: () => Promise<ColorCode>): Extension {
  return ViewPlugin.define((view) => new CodeColoring(view, load), { decorations: (plugin) => plugin.decorations });
}
