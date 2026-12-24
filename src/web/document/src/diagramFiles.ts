// Diagrams in the viewer (PRD NAV-5): a Mermaid diagram opens in the picture viewer as the page draws it, with Save
// PNG and Save SVG on the viewer's bar. Both files are drawn again in light colors on a transparent background, to
// share in documents and slides: the PNG at twice the diagram's own size, as Copy image draws it, and the SVG with
// its labels as SVG text, which programs other than browsers can show. The page makes the file and the host asks
// where to save it.
import type * as Render from '@markpad/render';
import { diagramImage } from './copy';
import { caught } from './errors';
import type { Size } from './framing';
import { base64Of } from './images';
import type { Viewer } from './viewer';

/** The file types a diagram saves as. */
export type DiagramFormat = 'png' | 'svg';

/**
 * Gives a diagram's own size from its SVG's view box.
 * @param viewBox The SVG's `viewBox` attribute: its left, top, width and height.
 * @returns The size, or undefined when the view box has no area.
 */
export function diagramSize(viewBox: string): Size | undefined {
  const [, , width = Number.NaN, height = Number.NaN] = viewBox.trim().split(/[\s,]+/).map(Number);
  return width > 0 && height > 0 ? { width, height } : undefined;
}

/**
 * Opens a drawn diagram in the viewer, with buttons that save it.
 * @param viewer The viewer.
 * @param block The diagram's `pre` element, which Mermaid has drawn.
 * @param renderReady The render package, which draws the files.
 * @param save Sends a file to the host to save: its type, and its bytes as base64, empty when it could not be made.
 */
export function showDiagram(
  viewer: Viewer,
  block: HTMLElement,
  renderReady: Promise<typeof Render>,
  save: (format: DiagramFormat, data: string) => void,
): void {
  const svg = block.querySelector(':scope > svg');
  const size = diagramSize(svg?.getAttribute('viewBox') ?? '');
  if (svg === null || size === undefined) {
    return;
  }

  // A copy of the page's drawing, so the viewer shows the diagram in the page's colors at once.
  const drawing = svg.cloneNode(true) as SVGSVGElement;
  drawing.style.removeProperty('max-width');
  const picture = document.createElement('div');
  picture.className = 'markpad-viewer-diagram';
  picture.append(drawing);
  const saveAs = (format: DiagramFormat): void => {
    fileOf(block, format, renderReady).then(
      (data) => save(format, data),
      (error: unknown) => {
        caught('saving a diagram', error);
        save(format, '');
      },
    );
  };
  viewer.show(picture, size, 'Diagram', [
    { text: 'Save PNG', name: 'Save diagram as PNG image', act: () => saveAs('png') },
    { text: 'Save SVG', name: 'Save diagram as SVG image', act: () => saveAs('svg') },
  ]);
}

/**
 * Makes a diagram's file, drawn again from its source.
 * @param block The diagram's `pre` element.
 * @param format The file type.
 * @param renderReady The render package.
 * @returns The file's bytes as base64.
 */
async function fileOf(block: HTMLElement, format: DiagramFormat, renderReady: Promise<typeof Render>): Promise<string> {
  const render = await renderReady;
  const source = render.drawnSource(block) ?? '';
  if (format === 'png') {
    const image = await diagramImage(await render.lightDrawing(source), true);
    return base64Of(image.png);
  }

  const markup = svgFile(await render.portableDrawing(source));
  return base64Of(new Blob([markup], { type: 'image/svg+xml' }));
}

/**
 * Makes an SVG file of a diagram's drawing: a document of its own, at the diagram's own size, on no background.
 * @param markup The drawing's SVG markup.
 * @returns The file's text.
 */
function svgFile(markup: string): string {
  const template = document.createElement('template');
  template.innerHTML = markup;
  const svg = template.content.querySelector('svg');
  const size = diagramSize(svg?.getAttribute('viewBox') ?? '');
  if (svg === null || size === undefined) {
    throw new Error('The diagram has no size to save.');
  }

  svg.setAttribute('width', String(size.width));
  svg.setAttribute('height', String(size.height));
  svg.style.removeProperty('max-width');
  svg.style.removeProperty('background-color');
  return '<?xml version="1.0" encoding="UTF-8"?>\n' + new XMLSerializer().serializeToString(svg) + '\n';
}
