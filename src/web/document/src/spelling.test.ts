import { markdown } from '@codemirror/lang-markdown';
import { EditorState } from '@codemirror/state';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { HostRequests } from './spelling';
import { uncheckedRanges, wordsIn, wordToCheck } from './spellingWords';

/**
 * Creates a Markdown document's state, parsed.
 * @param doc The document.
 * @returns The state.
 */
function stateOf(doc: string): EditorState {
  return EditorState.create({ doc, extensions: markdown() });
}

/**
 * Gets the word to check where a marker stands in a document; the marker is taken out first.
 * @param marked The document, with `|` where the user right-clicked.
 * @returns The word, or `undefined` for none.
 */
function wordAtMarker(marked: string): string | undefined {
  const position = marked.indexOf('|');
  return wordToCheck(stateOf(marked.replace('|', '')), position)?.word;
}

/**
 * Gets the text of each unchecked range of a whole document.
 * @param doc The document.
 * @returns The texts, in order.
 */
function uncheckedTexts(doc: string): string[] {
  const state = stateOf(doc);
  return uncheckedRanges(state, 0, state.doc.length).map((range) => state.sliceDoc(range.from, range.to));
}

describe('wordToCheck', () => {
  it.each([
    ['Sow the tom|atoe seeds.', 'tomatoe'],
    ['|Sow the seeds.', 'Sow'],
    ['the seeds|.', 'seeds'],
    ["the gardene|r's trowel", "gardener's"],
    ['the gardener\u2019|s trowel', 'gardener\u2019s'],
    ['well-rot|ted compost', 'rotted'],
    ['**bo|ld** words', 'bold'],
    ['Gärt|nerei', 'Gärtnerei'],
  ])('finds the word in %j', (marked, word) => {
    expect(wordAtMarker(marked)).toBe(word);
  });

  it.each([
    ['Sow the seeds. | Then water.'],
    ['Plant row|3 first.'],
    ['the snake_ca|se name'],
    ['Run `pip ins|tall` first.'],
    ['```\nfunc|toin\n```'],
    ['See [[Seed li|st]] for more.'],
    ['Tagged #veg|garden today.'],
    ['Visit https://example.com/seed|lings today.'],
    ['Area is $\\pi r^2 + 2 sq|rt$ here.'],
    ['---\ntitle: Seed|lings\n---\n\nBody text.'],
  ])('finds no word to check in %j', (marked) => {
    expect(wordAtMarker(marked)).toBeUndefined();
  });
});

describe('wordsIn', () => {
  it('lists the words of prose in order, leaving out code and words beside digits', () => {
    const state = stateOf('Sow `seeds` in row3 of the gardener\u2019s bed_2 today.');

    expect(wordsIn(state, 0, state.doc.length).map((word) => word.word)).toEqual([
      'Sow',
      'in',
      'of',
      'the',
      'gardener\u2019s',
      'today',
    ]);
  });
});

describe('uncheckedRanges', () => {
  it('leaves prose checked', () => {
    expect(uncheckedTexts('Sow the tomatoe seeds in May.')).toEqual([]);
  });

  it('covers code, addresses, tags, wikilinks and block identifiers', () => {
    const doc = 'Use `trowl` and [[Seed list|seeds]]. #veggies\n\n<https://example.com> ends here ^block-1';

    const texts = ['`trowl`', '[[Seed list|seeds]]', '#veggies', '<https://example.com>', '^block-1'];
    expect(uncheckedTexts(doc)).toEqual(texts);
  });

  it('covers front matter between --- lines and +++ lines', () => {
    expect(uncheckedTexts('---\ntags: [veg]\n---\nBody')).toEqual(['---\ntags: [veg]\n---\n']);
    expect(uncheckedTexts('+++\ntitle = "Veg"\n+++\nBody')).toEqual(['+++\ntitle = "Veg"\n+++\n']);
  });

  it('leaves a rule later in the document checked', () => {
    expect(uncheckedTexts('Body\n\n---\n\nMore body')).toEqual([]);
  });
});

describe('HostRequests', () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it('numbers requests and hands each answer to its own', async () => {
    const sent: [number, string][] = [];
    const requests = new HostRequests<string, { misspelled: boolean; suggestions: string[] }>(
      (request, word) => sent.push([request, word]),
      1000,
    );

    const first = requests.ask('tomatoe');
    const second = requests.ask('brocoli');
    requests.answer(1, { misspelled: true, suggestions: ['broccoli'] });
    requests.answer(0, { misspelled: false, suggestions: [] });

    expect(sent).toEqual([
      [0, 'tomatoe'],
      [1, 'brocoli'],
    ]);
    expect(await first).toEqual({ misspelled: false, suggestions: [] });
    expect(await second).toEqual({ misspelled: true, suggestions: ['broccoli'] });
  });

  it('gives no answer when the host does not answer in time', async () => {
    vi.useFakeTimers();
    const requests = new HostRequests<string, boolean>(() => undefined, 1000);

    const asked = requests.ask('tomatoe');
    vi.advanceTimersByTime(1000);

    expect(await asked).toBeUndefined();
  });
});
