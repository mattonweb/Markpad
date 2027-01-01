// Files dropped on the page outside the editor (PRD OPEN-5), which the host opens in tabs. The editor links a file
// dropped on its text instead (images.ts, PRD IMG-11), and takes the event before it gets here.

/**
 * Opens files dropped on the page while it shows a tab to read. A drag that began in the page is left alone: dragging
 * a picture carries a file too, and letting go of it should open nothing.
 * @param target The window, which every drop on the page reaches last.
 * @param takesFiles Whether a drop opens files now, which it does in Read mode.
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
    !event.defaultPrevented && !ownDrag && takesFiles() && event.dataTransfer?.types.includes('Files') === true;

  target.addEventListener('dragover', (event) => {
    if (accepts(event as DragEvent)) {
      event.preventDefault();
    }
  });
  target.addEventListener('drop', (event) => {
    if (accepts(event as DragEvent)) {
      event.preventDefault();
      open([...((event as DragEvent).dataTransfer?.files ?? [])]);
    }
  });
}
