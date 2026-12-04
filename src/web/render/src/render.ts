// The render package: draws what Markpad's rendered HTML only describes. Markdig, in C#, decides everything about the
// document's structure (docs/SDD.md section 4.1); this module never parses Markdown. The document page loads it
// beside its own script, and exported HTML will load it too (milestone 4).
import { highlightCode } from './code';
import { drawDiagrams, redrawDiagrams } from './diagrams';
import { drawMath } from './math';
import './render.css';

export { drawnSource, forgetDrawn } from './drawn';

/**
 * Draws math, code highlighting and diagrams under the root, skipping anything already drawn. Each library loads
 * the first time a document needs it, so a document with none of them loads none.
 * @param root The rendered HTML's container.
 */
export async function draw(root: ParentNode): Promise<void> {
  await drawMath(root);
  await highlightCode(root);
  await drawDiagrams(root);
}

/**
 * Draws the theme-dependent parts again, for when Windows switches between light and dark. Stylesheets follow the
 * theme by themselves; diagrams carry their colors in their SVG.
 * @param root The rendered HTML's container.
 */
export async function redraw(root: ParentNode): Promise<void> {
  await redrawDiagrams(root);
}
