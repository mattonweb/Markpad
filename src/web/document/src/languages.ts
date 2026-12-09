// Code-language suggestions (PRD EDIT-14): after an opening fence, as ```` ```py ````, the languages whose names start
// with what is typed are listed, each with its own name, and choosing one writes it. The list is the render
// package's, highlight.js's common languages with their aliases and the languages drawn otherwise, so a suggested
// language is one Read mode highlights or draws. Nothing is listed before a character is typed, so a fence closed
// or left without a language with Enter stays as typed. Plain functions over CodeMirror's state, so they test
// without a browser.
import type { Completion, CompletionContext, CompletionResult } from '@codemirror/autocomplete';
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import type { EditorState } from '@codemirror/state';
import type { CodeLanguage } from '@markpad/render';

/** An opening fence, up to three spaces in, with a language being typed after it. */
const typedLanguage = /^ {0,3}(?:`{3,}|~{3,})([\w#+.-]+)$/u;

/** The most time finding the fence's block spends parsing up to it before it settles for the tree it has. */
const parseMilliseconds = 50;

/**
 * Finds the language being typed after a fence that opens a code block, not one that closes it.
 * @param state The editor state.
 * @param position The cursor.
 * @returns What is typed of the language, or `undefined` when the cursor is not after an opening fence.
 */
export function fenceLanguageAt(state: EditorState, position: number): string | undefined {
  const line = state.doc.lineAt(position);
  const typed = typedLanguage.exec(line.text.slice(0, position - line.from))?.[1];
  if (typed === undefined) {
    return undefined;
  }

  const tree = ensureSyntaxTree(state, position, parseMilliseconds) ?? syntaxTree(state);
  const innermost = tree.resolveInner(position, -1);
  for (let node: typeof innermost | null = innermost; node !== null; node = node.parent) {
    if (node.name === 'FencedCode') {
      return state.doc.lineAt(node.from).number === line.number ? typed : undefined;
    }
  }

  return undefined;
}

/**
 * Makes the languages into completions: each name, with the language's own name beside it.
 * @param languages The languages.
 * @returns The completions.
 */
export function languageOptions(languages: readonly CodeLanguage[]): Completion[] {
  return languages.map((language) => ({ label: language.name, detail: language.title }));
}

/**
 * Suggests the languages whose names start with the one being typed after an opening fence.
 * @param context The completion request.
 * @param options Gets the languages as completions, which loads highlight.js the first time.
 * @returns The suggestions, or `null` when no language is being typed or none starts with it.
 */
export async function completeLanguage(
  context: CompletionContext,
  options: () => Promise<readonly Completion[]>,
): Promise<CompletionResult | null> {
  const typed = fenceLanguageAt(context.state, context.pos);
  if (typed === undefined) {
    return null;
  }

  const start = typed.toLowerCase();
  const matches = (await options()).filter((option) => option.label.startsWith(start));
  return matches.length === 0 ? null : { from: context.pos - typed.length, options: matches, filter: false };
}
