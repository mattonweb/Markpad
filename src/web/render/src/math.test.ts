import { describe, expect, it } from 'vitest';
import { readMath } from './math';

describe('readMath', () => {
  it('removes the inline delimiters Markdig writes', () => {
    expect(readMath('\\(A = \\pi r^2\\)', false)).toEqual({ tex: 'A = \\pi r^2', display: false });
  });

  it('removes the display delimiters and their surrounding lines', () => {
    expect(readMath('\n\\[\nV = l \\times w\n\\]', false)).toEqual({ tex: 'V = l \\times w', display: true });
  });

  it('keeps text with no delimiters, as a fenced math block holds it', () => {
    expect(readMath('\\frac{a}{b}\n', true)).toEqual({ tex: '\\frac{a}{b}', display: true });
  });
});
