// The slash menu (PRD LIVE-10): in Live Preview, `/` at the start of an empty line lists the blocks to insert,
// filtered by the letters typed after it. Choosing one takes the `/` and those letters away and inserts the block's
// ordinary Markdown as one change, so one undo takes it all back. The blocks the toolbar has run its commands; the
// rest are inserted as the toolbar inserts a table. Plain functions over CodeMirror's state, so they test without a
// browser.
import {
  type Completion,
  type CompletionContext,
  type CompletionResult,
  pickedCompletion,
} from '@codemirror/autocomplete';
import { ensureSyntaxTree, syntaxTree } from '@codemirror/language';
import { type EditorState, type Extension, Facet, type TransactionSpec } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import { format, type FormatCommand, insertBlock } from './formatting';

/** A block the toolbar has no command for: its Markdown, ending with a line break, and where the cursor goes in it. */
interface BlockTemplate {
  readonly text: string;
  readonly cursor: number;
}

/** The blocks only the slash menu inserts. */
const templates = {
  callout: { text: '> [!note]\n> \n', cursor: 12 },
  math: { text: '$$\n\n$$\n', cursor: 3 },
  mermaid: { text: '```mermaid\n\n```\n', cursor: 11 },
  rule: { text: '---\n', cursor: 4 },
} as const satisfies Record<string, BlockTemplate>;

/** A block only the slash menu inserts. */
type TemplateCommand = keyof typeof templates;

/** The menu's commands: the toolbar's, the blocks only the menu inserts, and Image, which the host answers. */
export type SlashCommand = FormatCommand | TemplateCommand | 'image';

/** The menu's commands that insert a block, which are all but Image. */
export type BlockCommand = Exclude<SlashCommand, 'image'>;

/** The menu's items in order: the command, its label, and the Markdown it starts with, shown beside the label. */
const items: readonly (readonly [SlashCommand, string, string])[] = [
  ['heading1', 'Heading 1', '#'],
  ['heading2', 'Heading 2', '##'],
  ['heading3', 'Heading 3', '###'],
  ['bulletList', 'Bullet list', '-'],
  ['numberedList', 'Numbered list', '1.'],
  ['taskList', 'Task list', '- [ ]'],
  ['quote', 'Quote', '>'],
  ['callout', 'Callout', '> [!note]'],
  ['codeBlock', 'Code block', '```'],
  ['math', 'Math block', '$$'],
  ['mermaid', 'Mermaid diagram', '```mermaid'],
  ['table', 'Table', '| |'],
  ['image', 'Image', '![]()'],
  ['rule', 'Horizontal rule', '---'],
];

/** The letters a filter can be typed with. */
const filterLetters = /^[\p{L}\p{N}]*$/u;

/** A slash and its filter, the whole of the line before the cursor. */
const slashAtStart = /^\/([\p{L}\p{N}]*)$/u;

/** The blocks whose text is not Markdown, where a slash is only a slash. */
const literalBlocks: ReadonlySet<string> = new Set(['FencedCode', 'CodeBlock', 'HTMLBlock', 'CommentBlock']);

/** The most time finding the block at the cursor spends parsing up to it before it settles for the tree it has. */
const parseMilliseconds = 50;

/** Turns the menu on: Live Preview has it, Source mode does not. */
const slashMenuOn = Facet.define<boolean, boolean>({ combine: (values) => values.some(Boolean) });

/**
 * Turns the slash menu on, for the modes that have it.
 * @returns The extension.
 */
export function slashMenu(): Extension {
  return slashMenuOn.of(true);
}

/**
 * Finds the filter typed after a slash that starts the cursor's line, with nothing after the cursor.
 * @param state The editor state.
 * @param position The cursor.
 * @returns The filter, empty for a slash alone, or `undefined` when the menu does not open here.
 */
export function slashFilterAt(state: EditorState, position: number): string | undefined {
  const line = state.doc.lineAt(position);
  const typed = slashAtStart.exec(line.text.slice(0, position - line.from))?.[1];
  if (typed === undefined || position !== line.to) {
    return undefined;
  }

  return insideLiteral(state, position) ? undefined : typed;
}

/**
 * Tells whether a position is inside code, HTML or a comment.
 * @param state The editor state.
 * @param position The position.
 * @returns Whether it is.
 */
function insideLiteral(state: EditorState, position: number): boolean {
  const tree = ensureSyntaxTree(state, position, parseMilliseconds) ?? syntaxTree(state);
  const innermost = tree.resolveInner(position, -1);
  for (let node: typeof innermost | null = innermost; node !== null; node = node.parent) {
    if (literalBlocks.has(node.name)) {
      return true;
    }
  }

  return false;
}

/**
 * Gets the change that replaces a slash and its filter with a block.
 * @param state The editor state.
 * @param from Where the slash is.
 * @param to Where the filter ends.
 * @param command The block, which is not Image.
 * @returns The change.
 */
export function slashChange(
  state: EditorState,
  from: number,
  to: number,
  command: BlockCommand,
): TransactionSpec {
  const removal = state.update({ changes: { from, to }, selection: { anchor: from } });
  const spec = isTemplate(command) ? templateChange(removal.state, templates[command]) : format(removal.state, command);
  if (spec === null) {
    return { changes: removal.changes, selection: removal.selection };
  }

  const insertion = removal.state.update(spec);
  return { changes: removal.changes.compose(insertion.changes), selection: insertion.selection, scrollIntoView: true };
}

/**
 * Tells whether a command inserts a block only the menu inserts.
 * @param command The command.
 * @returns Whether it does.
 */
function isTemplate(command: BlockCommand): command is TemplateCommand {
  return command in templates;
}

/**
 * Gets the change that inserts a block only the menu inserts.
 * @param state The editor state.
 * @param template The block.
 * @returns The change.
 */
function templateChange(state: EditorState, template: BlockTemplate): TransactionSpec {
  return insertBlock(state, template.text, template.cursor, template.cursor);
}

/**
 * Runs the command a user chose from the menu.
 * @param view The editor.
 * @param completion The menu's item.
 * @param command Its command.
 * @param range From the slash to the end of its filter.
 * @param pickImage Asks the host for an image to insert.
 */
function choose(
  view: EditorView,
  completion: Completion,
  command: SlashCommand,
  range: { from: number; to: number },
  pickImage: () => void,
): void {
  const annotations = pickedCompletion.of(completion);
  const userEvent = 'input.complete';
  if (command === 'image') {
    view.dispatch({ changes: range, selection: { anchor: range.from }, annotations, userEvent });
    pickImage();
    return;
  }

  view.dispatch(view.state.update(slashChange(view.state, range.from, range.to, command), { annotations, userEvent }));
}

/**
 * Lists the blocks for the slash at the cursor, kept in the menu's order while the filter matches them equally.
 * @param context What the editor asks about.
 * @param pickImage Asks the host for an image to insert, for the Image item.
 * @returns The completions, or `null` when the menu is off or does not open here.
 */
export function completeSlash(context: CompletionContext, pickImage: () => void): CompletionResult | null {
  const typed = context.state.facet(slashMenuOn) ? slashFilterAt(context.state, context.pos) : undefined;
  if (typed === undefined) {
    return null;
  }

  const options = items.map(
    ([command, label, detail], index): Completion => ({
      label,
      detail,
      boost: -index,
      apply: (view, completion, from, to) => choose(view, completion, command, { from: from - 1, to }, pickImage),
    }),
  );
  return { from: context.pos - typed.length, options, validFor: filterLetters };
}
