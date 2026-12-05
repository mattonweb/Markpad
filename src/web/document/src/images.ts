// Pasting and dropping images (PRD IMG-9). The page reads the image, as PNG when it was pasted, and sends it to the
// host, which saves it in the attachment folder and answers with the Markdown to insert at the cursor (docs/SDD.md
// section 4.5).
import type { Extension } from '@codemirror/state';
import { EditorView } from '@codemirror/view';

/** An image to save: its file name when it was dropped, its type, and its bytes as base64. */
export interface PageImage {
  readonly name: string | null;
  readonly contentType: string;
  readonly data: string;
}

/** The largest image the page sends, the same limit as the host's. */
export const maxImageBytes = 50 * 1024 * 1024;

/**
 * Picks the images out of pasted or dropped files.
 * @param files The files.
 * @returns The images no larger than the limit.
 */
function imagesIn(files: FileList | null | undefined): File[] {
  return [...(files ?? [])].filter((file) => file.type.startsWith('image/') && file.size <= maxImageBytes);
}

/**
 * Encodes an image as PNG, the format pasted images are saved in.
 * @param image The image.
 * @returns The PNG.
 */
async function toPng(image: Blob): Promise<Blob> {
  if (image.type === 'image/png') {
    return image;
  }

  const bitmap = await createImageBitmap(image);
  const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
  canvas.getContext('2d')?.drawImage(bitmap, 0, 0);
  bitmap.close();
  return canvas.convertToBlob({ type: 'image/png' });
}

/**
 * Reads an image's bytes as base64, the form the bridge carries.
 * @param image The image.
 * @returns The base64 text.
 */
async function base64Of(image: Blob): Promise<string> {
  const address = await new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(reader.error ?? new Error('The image could not be read.'));
    reader.readAsDataURL(image);
  });
  return address.slice(address.indexOf(',') + 1);
}

/**
 * Reads images one after another, so their links arrive in the order they were pasted or dropped.
 * @param files The images.
 * @param pasted Whether they were pasted, so are saved as PNG without a name.
 * @param send Sends each image to the host.
 */
async function sendAll(files: File[], pasted: boolean, send: (image: PageImage) => void): Promise<void> {
  for (const file of files) {
    const image = pasted ? await toPng(file) : file;
    send({ name: pasted ? null : file.name, contentType: image.type, data: await base64Of(image) });
  }
}

/**
 * Takes pasted and dropped images. A paste that also holds text, as a copy from a spreadsheet does, pastes the text.
 * @param send Sends each image to the host.
 * @returns The extension.
 */
export function imageInput(send: (image: PageImage) => void): Extension {
  return EditorView.domEventHandlers({
    paste: (event) => {
      const files = imagesIn(event.clipboardData?.files);
      if (files.length === 0 || event.clipboardData?.types.includes('text/plain') === true) {
        return false;
      }

      event.preventDefault();
      sendAll(files, true, send).catch((error: unknown) => console.error(error));
      return true;
    },
    dragover: (event) => {
      if (event.dataTransfer?.types.includes('Files') !== true) {
        return false;
      }

      event.preventDefault();
      return true;
    },
    drop: (event, view) => {
      const files = imagesIn(event.dataTransfer?.files);
      if (files.length === 0) {
        return false;
      }

      event.preventDefault();
      const position = view.posAtCoords({ x: event.clientX, y: event.clientY });
      view.dispatch({ selection: { anchor: position ?? view.state.selection.main.head } });
      view.focus();
      sendAll(files, false, send).catch((error: unknown) => console.error(error));
      return true;
    },
  });
}
