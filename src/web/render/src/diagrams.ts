// Draws the Mermaid diagrams Markdig marks as `<pre class="mermaid">`. Mermaid is large, so it loads only when a
// document has a diagram. Drawings are cached by theme and source, so drawing the same diagram again is free.
import { drawnSource, forgetDrawn, markDrawn } from './drawn';

type Mermaid = typeof import('mermaid').default;

const darkScheme = '(prefers-color-scheme: dark)';

/** The drawings made so far, by theme and source. */
const cache = new Map<string, string>();

let nextId = 0;
let mermaidReady: Promise<Mermaid> | undefined;

/**
 * Draws every diagram under the root that has not been drawn yet.
 * @param root The rendered HTML's container.
 */
export async function drawDiagrams(root: ParentNode): Promise<void> {
  const blocks = [...root.querySelectorAll<HTMLElement>('pre.mermaid')]
    .filter((block) => drawnSource(block) === undefined);
  for (const block of blocks) {
    await drawDiagram(block, block.textContent ?? '');
  }
}

/**
 * Draws every diagram under the root again in the current theme, for when Windows switches between light and dark.
 * @param root The rendered HTML's container.
 */
export async function redrawDiagrams(root: ParentNode): Promise<void> {
  for (const block of root.querySelectorAll<HTMLElement>('pre.mermaid')) {
    const source = drawnSource(block);
    if (source !== undefined) {
      forgetDrawn(block);
      await drawDiagram(block, source);
    }
  }
}

/**
 * Draws one diagram in place. A diagram Mermaid cannot read keeps its source and shows Mermaid's message under it.
 * @param block The `pre` element holding the diagram.
 * @param source The diagram's source.
 */
async function drawDiagram(block: HTMLElement, source: string): Promise<void> {
  const theme = window.matchMedia(darkScheme).matches ? 'dark' : 'default';
  try {
    block.innerHTML = await drawing(theme, source);
    block.classList.add('markpad-diagram');
    block.classList.remove('markpad-diagram-failed');
  } catch (error) {
    showFailure(block, source, error);
  }

  markDrawn(block, source);
}

/**
 * Gives a diagram's SVG, from the cache or from Mermaid.
 * @param theme Mermaid's theme name.
 * @param source The diagram's source.
 * @returns The SVG markup, which Mermaid has sanitized.
 */
async function drawing(theme: 'dark' | 'default', source: string): Promise<string> {
  const key = theme + '\n' + source;
  const cached = cache.get(key);
  if (cached !== undefined) {
    return cached;
  }

  const mermaid = await loadMermaid();
  mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme });
  const id = 'markpad-diagram-' + String(nextId++);
  try {
    const { svg } = await mermaid.render(id, source);
    cache.set(key, svg);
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
