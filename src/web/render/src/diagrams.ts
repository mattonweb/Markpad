// Draws the Mermaid diagrams Markdig marks as `<pre class="mermaid">`. Mermaid is large, so it loads only when a
// document has a diagram. Drawings for the screen are cached by theme and source, so drawing the same diagram again
// is free.
import { drawnSource, forgetDrawn, markDrawn } from './drawn';

type Mermaid = typeof import('mermaid').default;

const darkScheme = '(prefers-color-scheme: dark)';

/** What a drawing is for: the screen, in the page's theme, or printing, which is always light (PRD EXP-4). */
export type DrawTarget = 'screen' | 'print';

/** Mermaid's names for its light and dark themes. */
export type MermaidTheme = 'default' | 'dark';

/**
 * How to draw: Mermaid's theme, whether the drawing may come from the cache and go into it, and whether labels are
 * HTML, as Mermaid draws them by default, or SVG text, which programs other than browsers can show.
 */
interface DrawStyle {
  readonly theme: MermaidTheme;
  readonly cached: boolean;
  readonly htmlLabels: boolean;
}

/** The drawings made so far for the screen, by theme and source. */
const cache = new Map<string, string>();

/** Takes what Mermaid threw for a diagram it could not draw in place. Exported HTML, which has no log, sets none. */
let diagramFailed: (error: unknown) => void = () => undefined;

let nextId = 0;
let mermaidReady: Promise<Mermaid> | undefined;

/**
 * Sets what is told of each diagram that cannot be drawn in place, beside the message the diagram shows, so the
 * document page can log it.
 * @param failed Takes what Mermaid threw, whose message can quote the diagram.
 */
export function onDiagramFailure(failed: (error: unknown) => void): void {
  diagramFailed = failed;
}

/**
 * Draws every diagram under the root that has not been drawn yet.
 * @param root The rendered HTML's container.
 * @param target What the drawings are for.
 */
export async function drawDiagrams(root: ParentNode, target: DrawTarget = 'screen'): Promise<void> {
  const blocks = [...root.querySelectorAll<HTMLElement>('pre.mermaid')]
    .filter((block) => drawnSource(block) === undefined);
  const style = styleFor(target);
  for (const block of blocks) {
    await drawDiagram(block, block.textContent ?? '', style);
  }
}

/**
 * Gives the Mermaid theme to draw in.
 * @param target What the drawing is for.
 * @param prefersDark Whether the page's color scheme is dark.
 * @returns Mermaid's theme name.
 */
export function mermaidTheme(target: DrawTarget, prefersDark: boolean): MermaidTheme {
  return target === 'screen' && prefersDark ? 'dark' : 'default';
}

/**
 * Draws every diagram under the root again in the current theme, for when Windows switches between light and dark.
 * @param root The rendered HTML's container.
 */
export async function redrawDiagrams(root: ParentNode): Promise<void> {
  const style = styleFor('screen');
  for (const block of root.querySelectorAll<HTMLElement>('pre.mermaid')) {
    const source = drawnSource(block);
    if (source !== undefined) {
      forgetDrawn(block);
      await drawDiagram(block, source, style);
    }
  }
}

/**
 * Draws a diagram in light colors, as printing does, for copying it as an image (PRD NAV-8). The drawing stays out
 * of the page and out of the cache.
 * @param source The diagram's source.
 * @returns The SVG markup, which Mermaid has sanitized.
 */
export function lightDrawing(source: string): Promise<string> {
  return drawing(styleFor('print'), source);
}

/**
 * Draws a diagram in light colors with its labels as SVG text, for saving as an SVG file (PRD NAV-5): Mermaid's
 * usual labels are HTML inside the SVG, which browsers show and most other programs, such as Word, PowerPoint and
 * Inkscape, leave out. The drawing stays out of the page and out of the cache.
 * @param source The diagram's source.
 * @returns The SVG markup, which Mermaid has sanitized.
 */
export function portableDrawing(source: string): Promise<string> {
  return drawing({ theme: 'default', cached: false, htmlLabels: false }, source);
}

/**
 * Gives how to draw for a target. The print copy sits beside the screen's copy of the same diagram, and a cached
 * drawing repeats the ids its arrowheads point to; those would find the hidden screen copy first and print no
 * arrowheads. So printing always draws anew, and its drawings stay out of the cache.
 * @param target What the drawing is for.
 * @returns How to draw.
 */
function styleFor(target: DrawTarget): DrawStyle {
  return {
    theme: mermaidTheme(target, window.matchMedia(darkScheme).matches),
    cached: target === 'screen',
    htmlLabels: true,
  };
}

/**
 * Draws one diagram in place. A diagram Mermaid cannot read keeps its source and shows Mermaid's message under it.
 * @param block The `pre` element holding the diagram.
 * @param source The diagram's source.
 * @param style How to draw.
 */
async function drawDiagram(block: HTMLElement, source: string, style: DrawStyle): Promise<void> {
  try {
    block.innerHTML = await drawing(style, source);
    block.classList.add('markpad-diagram');
    block.classList.remove('markpad-diagram-failed');
  } catch (error) {
    showFailure(block, source, error);
    diagramFailed(error);
  }

  markDrawn(block, source);
}

/**
 * Gives a diagram's SVG, from the cache or from Mermaid.
 * @param style How to draw.
 * @param source The diagram's source.
 * @returns The SVG markup, which Mermaid has sanitized.
 */
async function drawing(style: DrawStyle, source: string): Promise<string> {
  const key = style.theme + '\n' + source;
  const cached = style.cached ? cache.get(key) : undefined;
  if (cached !== undefined) {
    return cached;
  }

  const mermaid = await loadMermaid();
  // Each initialize starts again from Mermaid's defaults, so a portable drawing's labels do not stay SVG text.
  mermaid.initialize({
    startOnLoad: false,
    securityLevel: 'strict',
    theme: style.theme,
    htmlLabels: style.htmlLabels,
    flowchart: { htmlLabels: style.htmlLabels },
  });
  const id = 'markpad-diagram-' + String(nextId++);
  try {
    const { svg } = await mermaid.render(id, source);
    if (style.cached) {
      cache.set(key, svg);
    }

    return svg;
  } finally {
    document.getElementById(id)?.remove();
    document.getElementById('d' + id)?.remove();
  }
}

/**
 * Shows a diagram's source with the reason it could not be drawn.
 * @param block The diagram's `pre` element.
 * @param source The diagram's source.
 * @param error What Mermaid threw.
 */
function showFailure(block: HTMLElement, source: string, error: unknown): void {
  const message = document.createElement('span');
  message.className = 'markpad-diagram-message';
  message.textContent = 'Diagram error: ' + (error instanceof Error ? error.message : String(error));
  block.textContent = source;
  block.append(message);
  block.classList.add('markpad-diagram-failed');
  block.classList.remove('markpad-diagram');
}

/**
 * Loads Mermaid the first time a document needs it.
 * @returns Mermaid's API.
 */
function loadMermaid(): Promise<Mermaid> {
  mermaidReady ??= import('mermaid').then((module) => module.default);
  return mermaidReady;
}
