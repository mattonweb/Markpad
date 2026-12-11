// The data files' modes: YAML for `.yml` and `.yaml`, TOML for `.toml`, the formats Markdown front matter is written
// in. Each colors its syntax and nothing more; the Markdown tools, Live Preview and Read mode never reach them.
import { yaml } from '@codemirror/lang-yaml';
import { defaultHighlightStyle, indentUnit, StreamLanguage, syntaxHighlighting } from '@codemirror/language';
import { toml } from '@codemirror/legacy-modes/mode/toml';
import type { Extension } from '@codemirror/state';
import type { TabMode } from './bridge';

/** The modes a data file shows in, beside plain text. */
export type DataMode = 'yaml' | 'toml';

/** TOML's language: CodeMirror 5's TOML mode, which CodeMirror 6 runs as a stream parser. */
const tomlLanguage = StreamLanguage.define(toml);

/**
 * Tells whether a mode shows Markdown: Live Preview, Source or Read.
 * @param mode The mode.
 * @returns Whether it does, so the Markdown tools apply.
 */
export function isMarkdownMode(mode: TabMode): boolean {
  return mode === 'livePreview' || mode === 'source' || mode === 'read';
}

/**
 * Gets a data mode's language: its syntax colored, and for YAML an indent of two spaces, since YAML forbids tabs
 * there. Tab indents by the unit, so YAML is indented with spaces only.
 * @param mode The mode.
 * @returns The extensions.
 */
export function dataLanguage(mode: DataMode): Extension {
  const colors = syntaxHighlighting(defaultHighlightStyle);
  return mode === 'yaml' ? [yaml(), indentUnit.of('  '), colors] : [tomlLanguage, colors];
}
