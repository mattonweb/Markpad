// Spell checking in Live Preview and Source modes (PRD EDIT-15, docs/SDD.md section 12.31). The host checks words
// with Windows' spell checker: the page sends the words in view it has not asked about, underlines those the host
// calls misspelled, and on a right-click on a misspelled word puts the host's suggestions and Add to dictionary at the
// top of Markpad's menu. The browser's own checking stays off: it underlines a word only as it is typed, and keeps its
// suggestions to a menu that Markpad replaces.
import { Facet, StateEffect, type Extension, RangeSetBuilder } from '@codemirror/state';
import {
  Decoration,
  type DecorationSet,
  type EditorView,
  ViewPlugin,
  type ViewUpdate,
} from '@codemirror/view';
import type { MenuItem } from './menu';
import { type CheckedWord, wordsIn } from './spellingWords';

/** The host's answer for a word: whether it is misspelled, and the words to write instead, best first. */
export interface SpellingAnswer {
  readonly misspelled: boolean;
  readonly suggestions: readonly string[];
}

/** What spell checking asks of the host. */
export interface SpellingHost {
  /**
   * Asks which of some words are misspelled.
   * @returns Those that are, or `undefined` when no answer came.
   */
  checkWords(words: readonly string[]): Promise<readonly string[] | undefined>;

  /**
   * Asks whether a word is misspelled and what to write instead, for the right-click menu.
   * @returns The answer, or `undefined` when none came.
   */
  adviseSpelling(word: string): Promise<SpellingAnswer | undefined>;

  /** Adds a word to the user's dictionary. */
  addWord(word: string): void;
}

/** The most suggestions the menu shows, as a browser's own menu does. */
const mostSuggestions = 5;

/** How long the page waits after typing or scrolling stops before it checks the words in view, in milliseconds. */
const checkDelay = 300;

/** The most words one request to the host holds, which the host also holds to. */
const mostWords = 2000;

/**
 * What the host said of each word asked about, by the word as written: `true` for misspelled. Every tab shares it,
 * since the checker and its language are the same for all; a word being asked about has no entry yet.
 */
const known = new Map<string, boolean>();

/** The words asked about whose answer has not come yet. */
const asking = new Set<string>();

/** Whether a tab's editor checks spelling: in Live Preview and Source when the setting is on. */
export const spellChecked = Facet.define<boolean, boolean>({ combine: (values) => values.some(Boolean) });

/** Where spell checking asks the host, which the Markdown tools provide. */
export const spellingSource = Facet.define<() => SpellingHost, (() => SpellingHost) | undefined>({
  combine: (values) => values[0],
});

/** Tells the editor that answers came, so it underlines again. */
const wordsAnswered = StateEffect.define<null>();

/** The underline of a misspelled word. */
const misspelledMark = Decoration.mark({ class: 'cm-misspelled' });

/**
 * Underlines the misspelled words in view. The word the user is typing at the cursor is left alone until they leave
 * it, as a browser does, so a word is not called misspelled before it is finished.
 * @param view The editor.
 * @param typing Whether the last change was typing.
 * @returns The underlines.
 */
function underlinesIn(view: EditorView, typing: boolean): DecorationSet {
  const builder = new RangeSetBuilder<Decoration>();
  const cursor = view.state.selection.main.head;
  let reached = 0;
  for (const visible of view.visibleRanges) {
    for (const word of wordsIn(view.state, visible.from, visible.to)) {
      const atCursor = typing && word.from <= cursor && cursor <= word.to;
      if (known.get(word.word) === true && !atCursor && word.from >= reached) {
        builder.add(word.from, word.to, misspelledMark);
        reached = word.to;
      }
    }
  }

  return builder.finish();
}

/**
 * Gets the words in view the host has not been asked about.
 * @param view The editor.
 * @returns The words, each once, at most as many as one request holds.
 */
function unaskedIn(view: EditorView): string[] {
  const words = new Set<string>();
  for (const visible of view.visibleRanges) {
    for (const { word } of wordsIn(view.state, visible.from, visible.to)) {
      if (!known.has(word) && !asking.has(word) && words.size < mostWords) {
        words.add(word);
      }
    }
  }

  return [...words];
}

/**
 * Asks the host about the words in view it has not been asked about, then has the editor underline again.
 * @param view The editor.
 */
async function checkWordsIn(view: EditorView): Promise<void> {
  const host = view.state.facet(spellingSource)?.();
  const asked = unaskedIn(view);
  if (host === undefined || asked.length === 0) {
    return;
  }

  asked.forEach((word) => asking.add(word));
  const misspelled = await host.checkWords(asked);
  asked.forEach((word) => asking.delete(word));
  if (misspelled !== undefined) {
    const wrong = new Set(misspelled);
    asked.forEach((word) => known.set(word, wrong.has(word)));
    view.dispatch({ effects: wordsAnswered.of(null) });
  }
}

/**
 * Tells whether an update carries answers from the host.
 * @param update The update.
 * @returns Whether it does.
 */
function isAnswered(update: ViewUpdate): boolean {
  return update.transactions.some((transaction) => transaction.effects.some((effect) => effect.is(wordsAnswered)));
}

/** Keeps the underlines current as the text, the view and the answers change. */
const underlines = ViewPlugin.fromClass(
  class {
    decorations: DecorationSet;
    private typing = false;
    private timer: ReturnType<typeof setTimeout> | undefined;

    constructor(view: EditorView) {
      this.decorations = underlinesIn(view, false);
      this.schedule(view);
    }

    update(update: ViewUpdate): void {
      if (update.docChanged) {
        this.typing = update.transactions.some((transaction) => transaction.isUserEvent('input.type'));
      } else if (update.selectionSet) {
        this.typing = false;
      }

      if (update.docChanged || update.viewportChanged || update.selectionSet || isAnswered(update)) {
        this.decorations = underlinesIn(update.view, this.typing);
      }

      if (update.docChanged || update.viewportChanged) {
        this.schedule(update.view);
      }
    }

    destroy(): void {
      clearTimeout(this.timer);
    }

    /**
     * Checks the words in view once typing or scrolling stops.
     * @param view The editor.
     */
    private schedule(view: EditorView): void {
      clearTimeout(this.timer);
      this.timer = setTimeout(() => void checkWordsIn(view), checkDelay);
    }
  },
  { decorations: (plugin) => plugin.decorations },
);

/**
 * Gets spell checking for a tab's editor.
 * @returns The extension.
 */
export function spellChecking(): Extension {
  return [spellChecked.of(true), underlines];
}

/**
 * Gets the menu items that head the right-click menu on a misspelled word: its suggestions, then Add to dictionary.
 * @param view The editor.
 * @param target The word.
 * @param answer The host's answer, or `undefined` when none came.
 * @param host Adds the word to the dictionary.
 * @returns The items, with a separator after them; none for a correct word.
 */
export function spellingItems(
  view: EditorView,
  target: CheckedWord,
  answer: SpellingAnswer | undefined,
  host: SpellingHost,
): MenuItem[] {
  if (answer?.misspelled !== true) {
    return [];
  }

  const replace = (suggestion: string): void => {
    if (view.state.sliceDoc(target.from, target.to) === target.word) {
      view.dispatch({
        changes: { from: target.from, to: target.to, insert: suggestion },
        selection: { anchor: target.from + suggestion.length },
        userEvent: 'input.spelling',
      });
    }

    view.focus();
  };
  const suggestions: MenuItem[] = answer.suggestions
    .slice(0, mostSuggestions)
    .map((suggestion) => ({ label: suggestion, run: () => replace(suggestion) }));
  const add = (): void => {
    host.addWord(target.word);
    known.set(target.word, false);
    view.dispatch({ effects: wordsAnswered.of(null) });
    view.focus();
  };
  return [...suggestions, { label: 'Add to dictionary', run: add }, null];
}

/** Numbers the page's requests to the host and hands each answer to the request that waits for it. */
export class HostRequests<Question, Answer> {
  private next = 0;
  private readonly waiting = new Map<number, (answer: Answer | undefined) => void>();

  /**
   * Creates the requests.
   * @param send Sends a request to the host.
   * @param wait How long a request waits for its answer, in milliseconds.
   */
  constructor(
    private readonly send: (request: number, question: Question) => void,
    private readonly wait: number,
  ) {}

  /**
   * Asks the host.
   * @param question What to ask.
   * @returns The answer, or `undefined` when none came in time.
   */
  ask(question: Question): Promise<Answer | undefined> {
    const request = this.next;
    this.next += 1;
    return new Promise((resolve) => {
      this.waiting.set(request, resolve);
      setTimeout(() => this.answer(request, undefined), this.wait);
      this.send(request, question);
    });
  }

  /**
   * Takes the host's answer to a request.
   * @param request The request's number.
   * @param answer The answer.
   */
  answer(request: number, answer: Answer | undefined): void {
    this.waiting.get(request)?.(answer);
    this.waiting.delete(request);
  }
}
