// Highlights fenced code blocks that name a language highlight.js knows. Blocks with no language, or one it does not
// know, stay as plain text. highlight.js loads the first time a document has a block that names a language.
import { drawnSource, markDrawn } from './drawn';

type HighlightJs = typeof import('highlight.js/lib/common').default;

/** Languages whose blocks something other than highlight.js draws. */
const drawnElsewhere = new Set(['math', 'mermaid']);

let highlighterReady: Promise<HighlightJs> | undefined;

/**
 * Reads the language a code element's class names, as Markdig writes it: `language-python`.
 * @param className The element's class attribute.
 * @returns The language, or undefined when the class names none.
 */
export function languageOf(className: string): string | undefined {
  const match = /(?:^|\s)language-(\S+)/.exec(className);
  return match?.[1]?.toLowerCase();
}

/**
 * Highlights every code block under the root that has not been highlighted yet.
 * @param root The rendered HTML's container.
 */
export async function highlightCode(root: ParentNode): Promise<void> {
  const blocks = [...root.querySelectorAll('pre > code[class*="language-"]')].filter(needsHighlighting);
  if (blocks.length === 0) {
    return;
  }

  const highlighter = await loadHighlighter();
  for (const code of blocks) {
    highlight(highlighter, code);
  }
}

/**
 * Decides whether a code element is one highlight.js should draw and has not drawn yet.
 * @param code The `code` element.
 * @returns Whether to highlight it.
 */
function needsHighlighting(code: Element): boolean {
  const language = languageOf(code.className);
  return language !== undefined && !drawnElsewhere.has(language) && drawnSource(code) === undefined;
}

/**
 * Highlights one code element in place, unless highlight.js does not know its language.
 * @param highlighter highlight.js's API.
 * @param code The `code` element.
 */
function highlight(highlighter: HighlightJs, code: Element): void {
  const language = languageOf(code.className);
  if (language === undefined || highlighter.getLanguage(language) === undefined) {
    return;
  }

  const source = code.textContent ?? '';
  code.innerHTML = highlighter.highlight(source, { language, ignoreIllegals: true }).value;
  code.classList.add('hljs');
  markDrawn(code, source);
}

/** A color highlight.js gives part of some code, as the class its themes style. */
export interface CodeColor {
  readonly from: number;
  readonly to: number;
  readonly className: string;
}

/** Lists the colors of some code in a language, outer ones first: none for a language highlight.js does not know. */
export type ColorCode = (code: string, language: string) => readonly CodeColor[];

/**
 * Loads highlight.js, if no document has yet, for coloring code that stays text, as the editor's is.
 * @returns What lists the colors.
 */
export async function codeColorer(): Promise<ColorCode> {
  const highlighter = await loadHighlighter();
  return (code, language) =>
    highlighter.getLanguage(language) === undefined
      ? []
      : readColors(highlighter.highlight(code, { language, ignoreIllegals: true }).value);
}

/**
 * Reads the colors from the HTML highlight.js writes: the code, escaped, in nested `span` elements.
 * @param html The HTML.
 * @returns The colors, in the order their elements start.
 */
function readColors(html: string): CodeColor[] {
  const colors: { from: number; to: number; className: string }[] = [];
  const open: { to: number }[] = [];
  let position = 0;
  for (const [part, className] of html.matchAll(/<span class="([^"]*)">|<\/span>|&[^;]+;|[^<&]+/g)) {
    if (className !== undefined) {
      const color = { from: position, to: position, className };
      colors.push(color);
      open.push(color);
    } else if (part === '</span>') {
      const color = open.pop();
      if (color !== undefined) {
        color.to = position;
      }
    } else {
      // Each escape, such as &lt;, stands for one character.
      position += part.startsWith('&') ? 1 : part.length;
    }
  }

  return colors;
}

/** A language a fenced code block can name, as the editor suggests it after the opening fence (PRD EDIT-14). */
export interface CodeLanguage {
  /** The name a fence writes, as `python` or its alias `py`. */
  readonly name: string;
  /** The language's own name, as `Python`. */
  readonly title: string;
}

/** The languages something other than highlight.js draws, with their own names. */
const drawnLanguages: readonly CodeLanguage[] = [
  { name: 'math', title: 'Math' },
  { name: 'mermaid', title: 'Mermaid' },
];

/**
 * Lists the languages a fenced code block can name and be drawn: each of highlight.js's common languages under its
 * name, with math and Mermaid, then under its aliases. Loads highlight.js if no document has yet.
 * @returns The languages: the names in their order, then the aliases in theirs, so `python` comes before `patch`.
 */
export async function codeLanguages(): Promise<CodeLanguage[]> {
  const highlighter = await loadHighlighter();
  const languages = highlighter.listLanguages().map((name) => ({ name, language: highlighter.getLanguage(name) }));
  const names = languages.map(({ name, language }) => ({ name, title: language?.name ?? name }));
  const aliases = languages.flatMap(({ name, language }) =>
    (language?.aliases ?? []).map((alias) => ({ name: alias.toLowerCase(), title: language?.name ?? name })),
  );
  const byName = new Map<string, CodeLanguage>();
  for (const language of [...sorted([...names, ...drawnLanguages]), ...sorted(aliases)]) {
    if (!byName.has(language.name)) {
      byName.set(language.name, language);
    }
  }

  return [...byName.values()];
}

/**
 * Sorts languages by name.
 * @param languages The languages.
 * @returns A sorted copy.
 */
function sorted(languages: readonly CodeLanguage[]): CodeLanguage[] {
  return languages.toSorted((first, second) => first.name.localeCompare(second.name, 'en'));
}

/**
 * Loads highlight.js, with its common languages, the first time a document needs it.
 * @returns highlight.js's API.
 */
function loadHighlighter(): Promise<HighlightJs> {
  highlighterReady ??= import('highlight.js/lib/common').then((module) => module.default);
  return highlighterReady;
}
