// The print copy (PRD EXP-4). Printing and PDF show a Markdown document as Read mode renders it, whatever mode its tab
// is in, and in the light theme, since paper is white. The host renders the tab and sends the HTML in a `print`
// message; this module lays it out in an element of its own, which only print media shows, and waits until every image
// and drawing is ready, so that nothing prints half loaded. A plain-text document comes as its text in a `printText`
// message, and prints as that text in the editor's font (PRD PLAIN-5). Both print with a footer of their own, the
// document's name and the page numbers, in place of the browser's, which would show the page's internal address.
import type * as Render from '@markpad/render';

/**
 * Fills the print copy with a document's rendered HTML and draws it in light colors.
 * @param root The print copy's element.
 * @param body The rendered HTML.
 * @param title The document's title, its file name without the extension, which the footer shows.
 * @param render The render package.
 */
export async function preparePrint(
  root: HTMLElement,
  body: string,
  title: string,
  render: typeof Render,
): Promise<void> {
  const template = document.createElement('template');
  template.innerHTML = body;
  const images = [...template.content.querySelectorAll('img')];
  for (const image of images) {
    // A lazy image loads once it nears the view, which the hidden copy never does.
    image.loading = 'eager';
  }

  root.classList.replace('markpad-plain', 'markdown-body');
  footerSheet().textContent = pageFooter(title);
  root.replaceChildren(template.content);
  await render.draw(root, 'print');

  // An image that is missing or refused fails to decode; it prints as the browser shows it.
  await Promise.allSettled(images.map((image) => image.decode()));
}

/**
 * Fills the print copy with a plain-text document, set as text rather than parsed, so markup in it prints as written.
 * The copy drops GitHub's Markdown styles, which would shade a block of preformatted text, for the editor's font.
 * @param root The print copy's element.
 * @param text The document's text.
 * @param title The file name, which the footer shows beside the page numbers.
 */
export function preparePlainPrint(root: HTMLElement, text: string, title: string): void {
  const block = document.createElement('pre');
  block.textContent = text;
  root.classList.replace('markdown-body', 'markpad-plain');
  root.replaceChildren(block);
  footerSheet().textContent = pageFooter(title);
}

/**
 * Writes the page rule that puts the document's name and the page numbers in a print's footer (PRD EXP-4, PLAIN-5).
 * A page whose margin boxes have content prints without the browser's own footer, which would show the page's
 * internal address.
 * @param title The document's name.
 * @returns The style sheet's text.
 */
export function pageFooter(title: string): string {
  const box = 'font-family: system-ui, sans-serif; font-size: 9pt; color: #59636e;';
  return [
    '@media print {',
    '  @page {',
    `    @bottom-left { content: ${cssString(title)}; ${box} }`,
    `    @bottom-right { content: "Page " counter(page) " of " counter(pages); ${box} }`,
    '  }',
    '}',
  ].join('\n');
}

/**
 * Quotes text as a CSS string, so a file name cannot end the rule it is written into.
 * @param text The text.
 * @returns The quoted string.
 */
export function cssString(text: string): string {
  const escaped = [...text]
    .map((character) => {
      const code = character.codePointAt(0) ?? 0;
      if (character === '"' || character === '\\' || code < 0x20 || code === 0x7f) {
        return `\\${code.toString(16)} `;
      }

      return character;
    })
    .join('');
  return `"${escaped}"`;
}

/**
 * Gets the style element that holds the print's page rule, made the first time it is needed.
 * @returns The element.
 */
function footerSheet(): HTMLStyleElement {
  const existing = document.getElementById('markpad-print-page');
  if (existing instanceof HTMLStyleElement) {
    return existing;
  }

  const sheet = document.createElement('style');
  sheet.id = 'markpad-print-page';
  document.head.append(sheet);
  return sheet;
}
