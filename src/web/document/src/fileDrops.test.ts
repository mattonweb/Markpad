import { describe, expect, it, vi } from 'vitest';
import { openDroppedFiles } from './fileDrops';

/** Makes a drag event, which Node does not have, carrying one file or only text. */
function drag(type: string, types: readonly string[] = ['Files']): Event {
  const files = types.includes('Files') ? [new File(['# Beans'], 'beans.md')] : [];
  return Object.assign(new Event(type, { cancelable: true }), { dataTransfer: { types, files } });
}

/** Listens on a page that takes files or not, and collects the names of those it opens. */
function listen(takesFiles: boolean): { page: EventTarget; opened: string[] } {
  const page = new EventTarget();
  const opened: string[] = [];
  openDroppedFiles(
    page,
    () => takesFiles,
    (files) => opened.push(...files.map((file) => file.name)),
  );
  return { page, opened };
}

describe('openDroppedFiles', () => {
  it('opens a dropped file, and lets the drag land', () => {
    const { page, opened } = listen(true);
    const over = drag('dragover');
    page.dispatchEvent(over);
    page.dispatchEvent(drag('drop'));
    expect(over.defaultPrevented).toBe(true);
    expect(opened).toEqual(['beans.md']);
  });

  it('keeps a drop it takes from the editor, which would insert the text of the file', () => {
    const { page } = listen(true);
    const drop = drag('drop');
    const stop = vi.spyOn(drop, 'stopPropagation');
    page.dispatchEvent(drop);
    expect(stop).toHaveBeenCalledOnce();
  });

  it('leaves files to the Markdown editor, and dragged text always', () => {
    const editing = listen(false);
    const reading = listen(true);
    const file = drag('dragover');
    const text = drag('dragover', ['text/plain']);
    editing.page.dispatchEvent(file);
    reading.page.dispatchEvent(text);
    expect([file.defaultPrevented, text.defaultPrevented]).toEqual([false, false]);
  });

  it('opens nothing for a picture dragged within the page, and files again after it', () => {
    const { page, opened } = listen(true);
    page.dispatchEvent(new Event('dragstart'));
    page.dispatchEvent(drag('drop'));
    expect(opened).toEqual([]);
    page.dispatchEvent(new Event('dragend'));
    page.dispatchEvent(drag('drop'));
    expect(opened).toEqual(['beans.md']);
  });
});
