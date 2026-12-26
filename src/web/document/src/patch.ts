// Puts a new render in Read mode's view in place of the last one, changing only what differs.
import morphdom from 'morphdom';
import type * as Render from '@markpad/render';

/**
 * Shows rendered HTML. morphdom changes only what differs, so the scroll position holds and drawings whose source did
 * not change are kept.
 * @param view The rendered view.
 * @param body The rendered HTML.
 * @param render The render package.
 */
export function patchBody(view: HTMLElement, body: string, render: typeof Render): void {
  morphdom(view, '<main>' + body + '</main>', {
    childrenOnly: true,
    onBeforeElUpdated: (from, to) => keepDrawing(render, from, to),
  });
}

/**
 * Decides whether morphdom updates an element. A drawn element whose source has not changed keeps its drawing; one
 * whose source changed is forgotten so the next draw starts again.
 * @param render The render package.
 * @param from The element on the page.
 * @param to The element in the new HTML.
 * @returns Whether morphdom should update the element.
 */
function keepDrawing(render: typeof Render, from: HTMLElement, to: HTMLElement): boolean {
  const source = render.drawnSource(from);
  if (source === undefined) {
    return true;
  }

  if (source !== to.textContent) {
    render.forgetDrawn(from);
    return true;
  }

  const offset = to.getAttribute('data-source-from');
  if (offset !== null) {
    from.setAttribute('data-source-from', offset);
  }

  return false;
}
