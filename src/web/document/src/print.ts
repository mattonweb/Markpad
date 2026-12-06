// The print copy (PRD EXP-4). Printing and PDF show the document as Read mode renders it, whatever mode its tab is in,
// and in the light theme, since paper is white. The host renders the tab and sends the HTML in a `print` message; this
// module lays it out in an element of its own, which only print media shows, and waits until every image and drawing
// is ready, so that nothing prints half loaded.
import type * as Render from '@markpad/render';

/**
 * Fills the print copy with a document's rendered HTML and draws it in light colors.
 * @param root The print copy's element.
 * @param body The rendered HTML.
 * @param render The render package.
 */
export async function preparePrint(root: HTMLElement, body: string, render: typeof Render): Promise<void> {
  const template = document.createElement('template');
  template.innerHTML = body;
  const images = [...template.content.querySelectorAll('img')];
  for (const image of images) {
    // A lazy image loads once it nears the view, which the hidden copy never does.
    image.loading = 'eager';
  }

  root.replaceChildren(template.content);
  await render.draw(root, 'print');

  // An image that is missing or refused fails to decode; it prints as the browser shows it.
  await Promise.allSettled(images.map((image) => image.decode()));
}
