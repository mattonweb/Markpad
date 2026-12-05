// The diagram bundle of exported HTML: draws Mermaid diagrams when the exported file is opened in a browser. It is
// separate from the text bundle because Mermaid is most of the size, and Markpad adds it only to exports that have
// a diagram.
import { drawDiagrams } from './diagrams';

const root = document.querySelector('.markdown-body');
if (root !== null) {
  void drawDiagrams(root);
}
