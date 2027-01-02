// Files dropped on the page (PRD OPEN-5), which the host opens in tabs. The Markdown editor links a file dropped on
// its text instead (images.ts, PRD IMG-11), so its modes are left to it.

/**
 * Opens files dropped on the page. It takes each before the page's own elements see it, since CodeMirror would insert
 * a file's text in a plain-text tab. A drag that began in the page is left alone: dragging a picture carries a file
 * too, and letting go of it should open nothing.
 * @param target The window, which every drop on the page reaches first.
 * @param takesFiles Whether a drop opens files now, which it does in every mode but the Markdown editor's.
 * @param open Sends the files to the host to open.
 */
export function openDroppedFiles(
  target: EventTarget,
  takesFiles: () => boolean,
  open: (files: readonly File[]) => void,
): void {
  let ownDrag = false;
  target.addEventListener('dragstart', () => {
    ownDrag = true;
  });
  target.addEventListener('dragend', () => {
    ownDrag = false;
  });

  const accepts = (event: DragEvent): boolean =>
    !ownDrag && takesFiles() && event.dataTransfer?.types.includes('Files') === true;

  const take = (event: DragEvent): boolean => {
    if (!accepts(event)) {
      return false;
    }

    event.preventDefault();
    event.stopPropagation();
    return true;
  };

  target.addEventListener('dragover', (event) => void take(event as DragEvent), { capture: true });
  target.addEventListener(
    'drop',
    (event) => {
      if (take(event as DragEvent)) {
        open([...((event as DragEvent).dataTransfer?.files ?? [])]);
      }
    },
    { capture: true },
  );
}
