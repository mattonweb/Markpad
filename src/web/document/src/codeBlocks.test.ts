import { EditorState } from '@codemirror/state';
import { type DecorationSet, EditorView } from '@codemirror/view';
import { describe, expect, it } from 'vitest';
import type { PreviewEntry } from './bridge';
import { codeBlocks, codeBlockOf, codeText } from './codeBlocks';
import { colorBlock } from './codeColors';
import { livePreview, previewEffect, type PreviewHost } from './preview';

const host: PreviewHost = {
  draw: () => undefined,
  followLink: () => undefined,
  openPicture: () => undefined,
  codeColors: () => Promise.resolve(() => []),
};

const python = '<pre><code class="language-python">water(bed)\n</code></pre>\n';
const fenced = '```python\nwater(bed)\n```';

/** Makes a Live Preview state with one block's map drawn over it. */
function drawn(doc: string, block: string, html: string, cursor: number): EditorState {
  const from = doc.indexOf(block);
  const entry: PreviewEntry = ['w', from, from + block.length, html, 1];
  const state = EditorState.create({ doc, selection: { anchor: cursor }, extensions: livePreview(host) });
  return state.update({ effects: previewEffect(state, [entry], undefined, host) }).state;
}

/** Lists what is drawn, as `from-to:class`, `hidden`, an edge, or `copy`. */
function shown(state: EditorState): string[] {
  const found: string[] = [];
  for (const source of state.facet(EditorView.decorations)) {
    if (typeof source === 'function') {
      continue;
    }

    (source as DecorationSet).between(0, state.doc.length, (from, to, decoration) => {
      const spec = decoration.spec as { class?: string; widget?: { edge?: string } };
      const widget = spec.widget === undefined ? 'hidden' : (spec.widget.edge ?? 'copy');
      found.push(`${from}-${to}:${spec.class?.replaceAll('cm-lp-code', '') ?? widget}`);
    });
  }

  return found;
}

describe('codeBlockOf', () => {
  it('reads a fence, its language and the spaces that place it in a list', () => {
    const block = codeBlockOf(python, '  ```Python\n  water(bed)\n  ```', 10);
    expect(block).toEqual({ from: 10, to: 40, language: 'python', fenced: true, indent: 2 });
  });

  it('reads an indented block without the line break after it, even one that holds a fence', () => {
    const block = codeBlockOf('<pre><code>```js\n  dig\n</code></pre>', '    ```js\n      dig\n', 0);
    expect(block).toEqual({ from: 0, to: 19, language: undefined, fenced: false, indent: 4 });
  });

  it('leaves diagrams, math and everything else as widgets', () => {
    const others = ['<pre class="mermaid">graph TD</pre>', '<pre><code class="language-math">x</code></pre>', '<hr>'];
    expect(others.map((html) => codeBlockOf(html, '```\nx\n```', 0))).toEqual([undefined, undefined, undefined]);
  });
});

describe('a code block in Live Preview', () => {
  const doc = `Before\n\n${fenced}\n\nAfter`;

  it('is text in a box, its fences the edges, while the cursor is elsewhere', () => {
    expect(shown(drawn(doc, fenced, python, 0))).toEqual(['8-17:top', '18-18:line', '29-32:bottom']);
  });

  it('shows its fences while the cursor is on any of its lines', () => {
    expect(shown(drawn(doc, fenced, python, 20))).toEqual([
      '8-8:line fence top',
      '17-17:copy',
      '18-18:line',
      '29-29:line fence bottom',
    ]);
  });

  it('hides the spaces that place it in a list until the cursor is in it', () => {
    const block = '  ```python\n  water(bed)\n  ```';
    const list = `- Bed\n\n${block}\n\nAfter`;
    expect(shown(drawn(list, block, python, 0))).toContain('19-21:hidden');
    expect(shown(drawn(list, block, python, 25))).not.toContain('19-21:hidden');
  });

  it('takes a new line in at once, and leaves one after its closing fence out', () => {
    const state = drawn(doc, fenced, python, 28);
    const inside = state.update({ changes: { from: 28, insert: '\n  dig()' } }).state;
    expect(codeBlocks(inside).map((block) => inside.sliceDoc(block.from, block.to))).toEqual([
      '```python\nwater(bed)\n  dig()\n```',
    ]);
    const after = state.update({ changes: { from: 32, insert: '\nMore' } }).state;
    expect(codeBlocks(after).map((block) => after.sliceDoc(block.from, block.to))).toEqual([fenced]);
  });

  it('takes a new line in at the end of a fence not closed yet', () => {
    const open = '```python\nwater(bed)';
    const state = drawn(open, open, python, open.length);
    const typed = state.update({ changes: { from: open.length, insert: '\n' } }).state;
    expect(codeBlocks(typed)[0]?.to).toBe(open.length + 1);
  });

  it('holds the empty last line of a fence not closed yet, drawn only while the cursor is in the block', () => {
    const open = '```python\nwater(bed)';
    const typing = drawn(open + '\n', open, python, open.length + 1);
    expect(codeBlocks(typing).map((block) => [block.to, codeText(typing.doc, block)])).toEqual([[21, 'water(bed)']]);
    expect(shown(typing)).toContain('21-21:line bottom');
    expect(shown(drawn('A\n\n' + open + '\n', open, python, 0))).toEqual(['3-12:top', '13-13:line bottom']);
  });

  it('is gone once deleted', () => {
    const state = drawn(doc, fenced, python, 0).update({ changes: { from: 8, to: 32 } }).state;
    expect(codeBlocks(state)).toEqual([]);
  });
});

describe('codeText', () => {
  it('copies the code without its fences or the spaces that place it, keeping blank lines', () => {
    const block = '  ~~~\n  a\n\n    b\n  ~~~';
    const state = drawn(block, block, '<pre><code>a\n\n  b\n</code></pre>', 0);
    expect(codeBlocks(state).map((one) => codeText(state.doc, one))).toEqual(['a\n\n  b']);
  });
});

describe('colorBlock', () => {
  it('colors each line of a color that runs over several, past the spaces that place it', () => {
    const block = '  ```js\n  `a\n  b`\n  ```';
    const state = drawn(block, block, '<pre><code class="language-js">`a\nb`\n</code></pre>', 0);
    const colorsOf = (code: string): { from: number; to: number; className: string }[] => [
      { from: 0, to: code.length, className: 'hljs-string' },
    ];
    const marks = codeBlocks(state).flatMap((one) => colorBlock(state, one, colorsOf));
    expect(marks.map(({ from, to }) => state.sliceDoc(from, to))).toEqual(['`a', 'b`']);
  });
});
