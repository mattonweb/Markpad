// Remembers the source each drawn element was drawn from, so a page that patches new HTML in can keep a drawing
// whose source has not changed instead of drawing it again.

const sources = new WeakMap<Element, string>();

/**
 * Records that an element now shows a drawing of the given source.
 * @param element The element that was drawn into.
 * @param source The text the drawing was made from, as the rendered HTML held it.
 */
export function markDrawn(element: Element, source: string): void {
  sources.set(element, source);
}

/**
 * Forgets an element's drawing, so the next draw starts again from its source.
 * @param element The element.
 */
export function forgetDrawn(element: Element): void {
  sources.delete(element);
}

/**
 * Gives the source an element was drawn from.
 * @param element The element.
 * @returns The source, or undefined when the element has not been drawn.
 */
export function drawnSource(element: Element): string | undefined {
  return sources.get(element);
}
