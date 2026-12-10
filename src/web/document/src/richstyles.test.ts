import { describe, expect, it } from 'vitest';
import { declarations, mediaUse, opaqueColor, portableFonts, type StyleValues } from './richstyles';

/** Drawn styles as a browser gives them, for a plain inline element: no box, no lines. */
const plain: Readonly<Record<string, string>> = {
  color: 'rgb(31, 35, 40)',
  'font-family': '"Segoe UI", sans-serif',
  'font-size': '16px',
  'font-style': 'normal',
  'font-weight': '400',
  'line-height': '24px',
  'text-align': 'start',
  'white-space': 'normal',
  'list-style-type': 'disc',
  'margin-top': '0px',
  'margin-right': '0px',
  'margin-bottom': '0px',
  'margin-left': '0px',
  'padding-top': '0px',
  'padding-right': '0px',
  'padding-bottom': '0px',
  'padding-left': '0px',
  'border-top-style': 'none',
  'border-right-style': 'none',
  'border-bottom-style': 'none',
  'border-left-style': 'none',
  'background-color': 'rgba(0, 0, 0, 0)',
  'text-decoration-line': 'none',
  'border-collapse': 'separate',
  display: 'inline',
};

/**
 * Reads drawn styles from a plain element's, with some changed.
 * @param changed The styles that differ.
 * @returns The reader.
 */
function styles(changed: Readonly<Record<string, string>> = {}): StyleValues {
  const values = { ...plain, ...changed };
  return (name) => values[name] ?? '';
}

describe('declarations', () => {
  it('writes only the inherited styles that differ from the parent', () => {
    const own = styles({ 'font-weight': '600', color: 'rgb(9, 105, 218)' });
    expect(declarations(own, styles(), false)).toBe('color: #0969da; font-weight: 600');
  });

  it('writes every inherited style on the outermost element', () => {
    expect(declarations(styles(), undefined, false)).toContain("font-family: 'Segoe UI', sans-serif; font-size: 16px");
  });

  it('keeps a block margins, even zero ones, so a word processor does not add its own', () => {
    const own = styles({ 'margin-bottom': '16px', display: 'block' });
    expect(declarations(own, styles(), true))
      .toBe('margin-top: 0px; margin-right: 0px; margin-bottom: 16px; margin-left: 0px');
  });

  it('writes padding, borders and backgrounds that draw something, without transparency', () => {
    const own = styles({
      'padding-left': '16px',
      'border-left-style': 'solid',
      'border-left-width': '4px',
      'border-left-color': 'rgba(209, 217, 224, 0.7)',
      'background-color': 'rgb(246, 248, 250)',
      'text-decoration-line': 'line-through',
    });
    expect(declarations(own, styles(), false)).toBe(
      'padding-left: 16px; border-left: 4px solid #dfe4e9; background-color: #f6f8fa; text-decoration: line-through',
    );
  });

  it('writes alignments by side, without the browser prefix', () => {
    expect(declarations(styles({ 'text-align': '-webkit-right' }), styles(), false)).toBe('text-align: right');
    expect(declarations(styles(), undefined, false)).toContain('text-align: left;');
  });

  it('collapses a table border on the table, which its cells inherit', () => {
    const collapsed = styles({ 'border-collapse': 'collapse', display: 'block' });
    expect(declarations(collapsed, styles(), true)).toContain('border-collapse: collapse');
    expect(declarations(collapsed, collapsed, false)).toBe('');
  });
});

describe('opaqueColor', () => {
  it('writes an opaque color as hex', () => {
    expect(opaqueColor('rgb(31, 35, 40)')).toBe('#1f2328');
  });

  it('blends a transparent color with white, as it shows on a page', () => {
    expect(opaqueColor('rgba(0, 0, 0, 0.5)')).toBe('#808080');
    expect(opaqueColor('rgb(0 0 0 / 50%)')).toBe('#808080');
  });

  it('leaves a color in another form as it is', () => {
    expect(opaqueColor('color(srgb 1 0 0)')).toBe('color(srgb 1 0 0)');
  });
});

describe('portableFonts', () => {
  it('leaves out the names only style sheets know', () => {
    expect(portableFonts('-apple-system, BlinkMacSystemFont, "Segoe UI", "Noto Sans", Helvetica, sans-serif'))
      .toBe("'Segoe UI', 'Noto Sans', Helvetica, sans-serif");
    expect(portableFonts('ui-monospace, SFMono-Regular, "SF Mono", Menlo, Consolas, monospace'))
      .toBe("SFMono-Regular, 'SF Mono', Menlo, Consolas, monospace");
  });
});

describe('mediaUse', () => {
  it('skips dark styles', () => {
    expect(mediaUse('(prefers-color-scheme: dark)')).toBe('skip');
    expect(mediaUse('screen and (prefers-color-scheme: dark)')).toBe('skip');
  });

  it('always applies print and light styles, and styles with no condition', () => {
    expect(mediaUse('print')).toBe('always');
    expect(mediaUse('print, (prefers-color-scheme: light)')).toBe('always');
    expect(mediaUse('(prefers-color-scheme: light)')).toBe('always');
    expect(mediaUse('')).toBe('always');
  });

  it('applies any other condition when it matches in the frame', () => {
    expect(mediaUse('screen')).toBe('when');
    expect(mediaUse('(max-width: 544px)')).toBe('when');
  });
});
