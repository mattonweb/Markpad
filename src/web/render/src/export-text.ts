// The text bundle of exported HTML: typesets math and highlights code when the exported file is opened in a
// browser, without Markpad (docs/SDD.md section 4.3). It is built as one classic script, because a browser refuses
// ES modules on a page opened from disk, and Markpad adds it only to exports that have math or code.
import { highlightCode } from './code';
import { drawMath } from './math';
import './render.css';

const root = document.querySelector('.markdown-body');
if (root !== null) {
  void drawMath(root).then(() => highlightCode(root));
}
