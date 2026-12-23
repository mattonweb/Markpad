// The editor's light and dark colors (PRD UI-1). CodeMirror's own are light unless a state says it is dark, so each
// tab's state carries the dark theme while Windows, or Markpad's setting, is dark. The style sheet's own rules follow
// prefers-color-scheme by themselves.
import { defaultHighlightStyle, HighlightStyle, syntaxHighlighting } from '@codemirror/language';
import type { Extension } from '@codemirror/state';
import { EditorView } from '@codemirror/view';

/** The dark color for each color of CodeMirror's light syntax style: the same hue, light enough for a dark page. */
const darkColors: Readonly<Record<string, string>> = {
  '#404740': '#9198a1',
  '#708': '#d2a8ff',
  '#219': '#b1a7ff',
  '#164': '#7ee787',
  '#a11': '#ffa198',
  '#e40': '#ffa657',
  '#00f': '#79c0ff',
  '#30a': '#d2a8ff',
  '#085': '#56d364',
  '#167': '#76e3ea',
  '#256': '#9ecbd0',
  '#00c': '#79c0ff',
  '#940': '#d29922',
  '#f00': '#ff7b72',
};

/** CodeMirror's syntax style in dark colors, used only while a state is dark. */
export const darkHighlightStyle = HighlightStyle.define(
  defaultHighlightStyle.specs.map((spec) =>
    spec.color === undefined ? spec : { ...spec, color: darkColors[spec.color as string] },
  ),
  { themeType: 'dark' },
);

/** The editor's own parts in the dark: the gutter, the cursor's line, the selection, matches and panels. */
const darkTheme = EditorView.theme(
  {
    '.cm-gutters': { backgroundColor: '#1c1c1c', color: '#9198a1', borderRight: '1px solid #333333' },
    '.cm-activeLine': { backgroundColor: '#ffffff0f' },
    '.cm-selectionBackground': { background: '#3a3d41' },
    '&.cm-focused > .cm-scroller > .cm-selectionLayer .cm-selectionBackground': { background: '#1f3f63' },
    '.cm-selectionMatch': { backgroundColor: '#3fb95040' },
    '.cm-searchMatch': { backgroundColor: '#bb800966' },
    '.cm-searchMatch-selected': { backgroundColor: '#9e6a0399', outline: '1px solid #d29922' },
    '.cm-panels': { backgroundColor: '#212830', color: '#f0f6fc' },
    '.cm-panels-top': { borderBottom: '1px solid #3d444d' },
    '.cm-panels-bottom': { borderTop: '1px solid #3d444d' },
  },
  { dark: true },
);

/**
 * Gets the theme for a color scheme.
 * @param dark Whether the page is dark.
 * @returns The dark theme, or nothing for CodeMirror's own light one.
 */
export function themeFor(dark: boolean): Extension {
  return dark ? darkTheme : [];
}

/**
 * Gets the syntax colors, light or dark as the state is.
 * @returns The extension.
 */
export function syntaxColors(): Extension {
  return [syntaxHighlighting(defaultHighlightStyle, { fallback: true }), syntaxHighlighting(darkHighlightStyle)];
}

/**
 * Applies the page's color scheme now and each time it changes.
 * @param apply Takes whether the page is dark.
 */
export function followColorScheme(apply: (dark: boolean) => void): void {
  const query = window.matchMedia('(prefers-color-scheme: dark)');
  apply(query.matches);
  query.addEventListener('change', () => apply(query.matches));
}
