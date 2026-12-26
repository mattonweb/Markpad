// Every completion the editor offers, in one place. CodeMirror's autocompletion takes one list of sources for the
// whole editor, and two `autocompletion` extensions that each set their own list do not combine, so a new source is
// added here rather than in a module of its own. Markdown's own completions, such as HTML tags, stay off.
import { autocompletion, type CompletionSource } from '@codemirror/autocomplete';
import type { Extension } from '@codemirror/state';
import type { TabId } from './bridge';
import type { EditorHost } from './editorHost';
import { completeEmoji } from './emoji';
import { completeHeading } from './headings';
import { completeLanguage } from './languages';
import { selectedTable } from './previewState';
import { completeSlash } from './slash';

export { slashMenu } from './slash';

/** What the completions ask of the host. */
export type CompletionHost = Pick<EditorHost, 'headingsOf' | 'sendPickImage' | 'emojiOptions' | 'languageOptions'>;

/**
 * Keeps a source quiet while a table's cell is edited in place: the list would open on the drawn table, and the keys
 * that choose from it go to the cell's box.
 * @param source The source.
 * @returns The source, outside a drawn table.
 */
function outsideCells(source: CompletionSource): CompletionSource {
  return (context) => (selectedTable(context.state) === undefined ? source(context) : null);
}

/**
 * Gets the editor's completions: the headings while a link to one is typed (`headings.ts`), the emoji shortcodes
 * after a colon (`emoji.ts`), the languages after an opening fence (`languages.ts`), and in Live Preview the blocks
 * after a slash that starts an empty line (`slash.ts`).
 * @param host Gets the host, which gives the shown tab's headings, the emoji shortcodes and the code languages, and
 * answers the slash menu's Image with a file dialog; a getter, since the editor builds its tools before it holds the
 * host.
 * @param shown Gets the shown tab, if any.
 * @returns The extension.
 */
export function markdownCompletion(host: () => CompletionHost, shown: () => TabId | undefined): Extension {
  const sources: CompletionSource[] = [
    (context) => {
      const tabId = shown();
      return completeHeading(context, tabId === undefined ? [] : host().headingsOf(tabId));
    },
    (context) => completeEmoji(context, host().emojiOptions()),
    (context) => completeLanguage(context, () => host().languageOptions()),
    (context) =>
      completeSlash(context, () => {
        const tabId = shown();
        if (tabId !== undefined) {
          host().sendPickImage(tabId);
        }
      }),
  ];
  return autocompletion({
    override: sources.map(outsideCells),
    icons: false,
  });
}
