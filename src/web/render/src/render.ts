// The render package: draws what Markpad's rendered HTML only describes. Markdig, in C#, decides everything about the
// document's structure (docs/SDD.md section 4.1); this module never parses Markdown. The document page loads it
// beside its own script, and exported HTML will load it too (milestone 4).
import { highlightCode } from './code';
import { drawDates } from './dates';
import { drawDiagrams, redrawDiagrams, type DrawTarget } from './diagrams';
import { drawMath } from './math';
import './render.css';

export { codeColorer, codeLanguages, type CodeColor, type CodeLanguage, type ColorCode } from './code';
export { drawnSource, forgetDrawn } from './drawn';
export { lightDrawing, onDiagramFailure, portableDrawing } from './diagrams';
export type { DrawTarget } from './diagrams';

/**
 * Draws math, code highlighting, diagrams and the dates of a properties block under the root, skipping anything
 * already drawn. Each library loads
 * the first time a document needs it, so a document with none of them loads none.
 * @param root The rendered HTML's container.
 * @param target What the drawings are for: the screen, in the page's theme, or printing, in light colors.
 */
export async function draw(root: ParentNode, target: DrawTarget = 'screen'): Promise<void> {
  drawDates(root);
  await drawMath(root);
  await highlightCode(root);
  await drawDiagrams(root, target);
}

/**
 * Draws the theme-dependent parts again, for when Windows switches between light and dark. Stylesheets follow the
 * theme by themselves; diagrams carry their colors in their SVG.
 * @param root The rendered HTML's container.
 */
export async function redraw(root: ParentNode): Promise<void> {
  await redrawDiagrams(root);
}
