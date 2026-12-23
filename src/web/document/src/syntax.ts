// Each editor mode's language. Markdown's two editing modes color its syntax, Live Preview with its decorations; the
// data files' modes, YAML for `.yml` and `.yaml` and TOML for `.toml`, the formats Markdown front matter is written in,
// color theirs and show the problems the host finds; the Markdown tools, Live Preview and Read mode never reach them.
import { markdown } from '@codemirror/lang-markdown';
import { yaml } from '@codemirror/lang-yaml';
import { defaultHighlightStyle, indentUnit, StreamLanguage, syntaxHighlighting } from '@codemirror/language';
import { toml } from '@codemirror/legacy-modes/mode/toml';
import { lintGutter } from '@codemirror/lint';
import type { Extension } from '@codemirror/state';
import type { TabMode } from './bridge';
import { slashMenu } from './completions';
import { livePreview, type PreviewHost } from './preview';
import { problemTools } from './problems';

/** The modes the editor shows; Read mode hides it. */
export type EditorMode = Exclude<TabMode, 'read'>;

/** The modes a data file shows in, beside plain text. */
export type DataMode = 'yaml' | 'toml';

/** TOML's language: CodeMirror 5's TOML mode, which CodeMirror 6 runs as a stream parser. */
const tomlLanguage = StreamLanguage.define(toml);

/**
 * Gets the editor mode a load message's mode starts a tab in. A tab loaded for Read mode gets Source's state, which
 * a later switch reconfigures.
 * @param mode The tab's mode.
 * @returns The editor mode.
 */
export function editorModeOf(mode: TabMode): EditorMode {
  return mode === 'read' ? 'source' : mode;
}

/**
 * Tells whether a mode shows Markdown: Live Preview, Source or Read.
 * @param mode The mode.
 * @returns Whether it does, so the Markdown tools apply.
 */
export function isMarkdownMode(mode: TabMode): boolean {
  return mode === 'livePreview' || mode === 'source' || mode === 'read';
}

/**
 * Gets a data mode's language: its syntax colored, a gutter that marks the lines with problems, the keys that move
 * between them, and for YAML an indent of two spaces, since YAML forbids tabs there. Tab indents by the unit, so YAML
 * is indented with spaces only.
 * @param mode The mode.
 * @returns The extensions.
 */
export function dataLanguage(mode: DataMode): Extension {
  const shared = [syntaxHighlighting(defaultHighlightStyle), lintGutter(), problemTools()];
  return mode === 'yaml' ? [yaml(), indentUnit.of('  '), shared] : [tomlLanguage, shared];
}

/**
 * Gets an editor mode's language.
 * @param mode The mode, which is never Read: Read mode hides the editor.
 * @param markdownTools The Markdown tools: formatting, pasted images, links and completion.
 * @param host Where Live Preview's widgets ask for what they show.
 * @returns Markdown with Live Preview's decorations, Markdown with its coloring, a data file's language, or nothing
 * for plain text.
 */
export function modeLanguage(mode: EditorMode, markdownTools: Extension, host: PreviewHost): Extension {
  switch (mode) {
    case 'livePreview':
      return [markdownTools, markdown(), livePreview(host), slashMenu()];
    case 'source':
      return [markdownTools, markdown(), syntaxHighlighting(defaultHighlightStyle)];
    case 'yaml':
    case 'toml':
      return dataLanguage(mode);
    default:
      return [];
  }
}
