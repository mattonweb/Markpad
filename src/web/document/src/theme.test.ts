import { highlightingFor } from '@codemirror/language';
import { EditorState } from '@codemirror/state';
import { EditorView } from '@codemirror/view';
import { describe, expect, it } from 'vitest';
import { darkHighlightStyle, syntaxColors, themeFor } from './theme';

/** The lightest background dark text sits on: the page's `Canvas`, #121212, under the cursor line's highlight. */
const cursorLine = '#202020';

/** The least contrast WCAG 2.2 AA allows for text (PRD QUAL-3). */
const leastContrast = 4.5;

/**
 * Gets a color's relative luminance, as WCAG defines it.
 * @param color The color, as `#rrggbb`.
 * @returns The luminance.
 */
function luminance(color: string): number {
  const [red = 0, green = 0, blue = 0] = [1, 3, 5].map((start) => {
    const channel = Number.parseInt(color.slice(start, start + 2), 16) / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

describe('the dark theme', () => {
  it('gives every syntax color enough contrast', () => {
    const colors = darkHighlightStyle.specs.filter((spec) => 'color' in spec).map((spec) => String(spec.color));
    const faint = colors.filter(
      (color) => !((luminance(color) + 0.05) / (luminance(cursorLine) + 0.05) >= leastContrast),
    );
    expect(colors).not.toHaveLength(0);
    expect(faint).toEqual([]);
  });

  it.each([true, false])('makes a state dark only when the page is: %s', (dark) => {
    const state = EditorState.create({ extensions: themeFor(dark) });
    expect(state.facet(EditorView.darkTheme)).toBe(dark);
  });

  it('colors syntax differently in the dark', () => {
    const tags = darkHighlightStyle.specs.flatMap((spec) => ('color' in spec ? spec.tag : []));
    const classes = (dark: boolean) =>
      highlightingFor(EditorState.create({ extensions: [themeFor(dark), syntaxColors()] }), tags);
    expect(classes(true)).not.toBeNull();
    expect(classes(false)).not.toBeNull();
    expect(classes(true)).not.toBe(classes(false));
  });
});
