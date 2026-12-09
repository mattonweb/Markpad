// Typing a marker over a selection wraps it (PRD EDIT-12): `*`, `_`, `` ` ``, `~` or `=` typed while text is
// selected puts the character on both sides and keeps the text selected, so typing `*` twice makes it bold and `~`
// twice strikes it through, as in Obsidian. Typed in code, or with nothing selected, the character is typed as usual.
// Plain functions over CodeMirror's state, so they test without a browser.
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import { EditorSelection, type EditorState, type Extension, type TransactionSpec } from '@codemirror/state';
import { EditorView } from '@codemirror/view';

/** The characters that wrap a selection. */
const wrapMarkers: ReadonlySet<string> = new Set(['*', '_', '`', '~', '=']);

/** The syntax whose text is not Markdown, where a marker is only a character. */
const codeNodes: ReadonlySet<string> = new Set(['FencedCode', 'CodeBlock', 'InlineCode', 'HTMLBlock', 'CommentBlock']);

/** The most time finding the syntax at the selection spends parsing up to it before it settles for the tree it has. */
const parseMilliseconds = 50;

/**
 * Tells whether the text on one side of a position is inside code, HTML or a comment.
 * @param state The editor state.
 * @param position The position.
 * @param side 1 for the text after it, where a selection starts; -1 for the text before it, where one ends.
 * @returns Whether it is.
 */
export function insideCode(state: EditorState, position: number, side: -1 | 1): boolean {
  const tree = ensureSyntaxTree(state, position, parseMilliseconds) ?? syntaxTree(state);
  const innermost = tree.resolveInner(position, side);
  for (let node: typeof innermost | null = innermost; node !== null; node = node.parent) {
    if (codeNodes.has(node.name)) {
      return true;
    }
  }

  return false;
}

/**
 * Gets the change that wraps every selection in a typed character.
 * @param state The editor state.
 * @param typed The text typed.
 * @returns The change, or `null` when the text is not a marker, a selection is empty, or one starts or ends in code.
 */
export function wrapChange(state: EditorState, typed: string): TransactionSpec | null {
  const ranges = state.selection.ranges;
  if (!wrapMarkers.has(typed) || ranges.some((range) => range.empty)) {
    return null;
  }

  if (ranges.some((range) => insideCode(state, range.from, 1) || insideCode(state, range.to, -1))) {
    return null;
  }

  return state.changeByRange((range) => ({
    changes: [
      { from: range.from, insert: typed },
      { from: range.to, insert: typed },
    ],
    range: EditorSelection.range(range.anchor + 1, range.head + 1),
  }));
}

/**
 * Wraps the selection in a marker typed over it, in Live Preview and Source modes.
 * @returns The extension.
 */
export function markerInput(): Extension {
  return EditorView.inputHandler.of((view, _from, _to, text) => {
    const spec = view.composing ? null : wrapChange(view.state, text);
    if (spec === null) {
      return false;
    }

    view.dispatch(view.state.update(spec, { userEvent: 'input.type', scrollIntoView: true }));
    return true;
  });
}
