// Typesets the math Markdig marks: `<span class="math">\(…\)</span>` inline, `<div class="math">\[…\]</div>` for
// display math, and fenced `math` code blocks.
import { drawnSource, markDrawn } from './drawn';

/** TeX to typeset, and whether it is display math. */
export interface MathSource {
  readonly tex: string;
  readonly display: boolean;
}

/**
 * Reads the TeX out of a math element's text, removing the `\(…\)` or `\[…\]` delimiters Markdig writes.
 * @param text The element's text.
 * @param display Whether the element is display math when its text has no delimiters.
 * @returns The TeX and whether it is display math.
 */
export function readMath(text: string, display: boolean): MathSource {
  const trimmed = text.trim();
  if (trimmed.startsWith('\\(') && trimmed.endsWith('\\)')) {
    return { tex: trimmed.slice(2, -2).trim(), display: false };
  }

  if (trimmed.startsWith('\\[') && trimmed.endsWith('\\]')) {
    return { tex: trimmed.slice(2, -2).trim(), display: true };
  }

  return { tex: trimmed, display };
}

type Katex = typeof import('katex').default;

let katexReady: Promise<Katex> | undefined;

/**
 * Typesets every math element under the root that has not been drawn yet. KaTeX loads the first time a document
 * has math.
 * @param root The rendered HTML's container.
 */
export async function drawMath(root: ParentNode): Promise<void> {
  const inline = [...root.querySelectorAll('span.math, div.math')]
    .filter((element) => drawnSource(element) === undefined);
  const blocks = [...root.querySelectorAll('pre > code.language-math')]
    .map((code) => code.parentElement)
    .filter((block): block is HTMLElement => block !== null && drawnSource(block) === undefined);
  if (inline.length === 0 && blocks.length === 0) {
    return;
  }

  const katex = await loadKatex();
  for (const element of inline) {
    typeset(katex, element, element.tagName === 'DIV');
  }

  for (const block of blocks) {
    block.classList.add('markpad-math-block');
    typeset(katex, block, true);
  }
}

/**
 * Typesets one element's math in place.
 * @param katex KaTeX's API.
 * @param element The element.
 * @param display Whether the math is display math when its text has no delimiters.
 */
function typeset(katex: Katex, element: Element, display: boolean): void {
  const source = element.textContent ?? '';
  const math = readMath(source, display);
  katex.render(math.tex, element as HTMLElement, {
    displayMode: math.display,
    throwOnError: false,
    output: 'htmlAndMathml',
  });
  markDrawn(element, source);
}

/**
 * Loads KaTeX the first time a document needs it.
 * @returns KaTeX's API.
 */
function loadKatex(): Promise<Katex> {
  katexReady ??= import('katex').then((module) => module.default);
  return katexReady;
}
