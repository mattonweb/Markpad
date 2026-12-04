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

/**
 * Loads highlight.js, with its common languages, the first time a document needs it.
 * @returns highlight.js's API.
 */
function loadHighlighter(): Promise<HighlightJs> {
  highlighterReady ??= import('highlight.js/lib/common').then((module) => module.default);
  return highlighterReady;
}
