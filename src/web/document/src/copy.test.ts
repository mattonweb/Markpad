import { describe, expect, it } from 'vitest';
import { codeToCopy, copyKindOf, imageSize } from './copy';

describe('copyKindOf', () => {
  it('copies a fenced or indented code block as code', () => {
    expect(copyKindOf('', 'language-python')).toBe('code');
    expect(copyKindOf('', '')).toBe('code');
  });

  it('copies a drawn diagram as an image', () => {
    expect(copyKindOf('mermaid markpad-diagram', undefined)).toBe('diagram');
  });

  it('gives no button to a diagram Mermaid has not drawn or could not draw', () => {
    expect(copyKindOf('mermaid', undefined)).toBeUndefined();
    expect(copyKindOf('mermaid markpad-diagram-failed', undefined)).toBeUndefined();
  });

  it('gives no button to math, before or after KaTeX draws it', () => {
    expect(copyKindOf('', 'language-math')).toBeUndefined();
    expect(copyKindOf('markpad-math-block', undefined)).toBeUndefined();
  });

  it('gives no button to a pre with no code element', () => {
    expect(copyKindOf('', undefined)).toBeUndefined();
  });
});

describe('codeToCopy', () => {
  it('leaves out the line break Markdig ends a code block with', () => {
    expect(codeToCopy('def greet(name):\n    return name\n')).toBe('def greet(name):\n    return name');
  });

  it('keeps blank lines the code itself ends with', () => {
    expect(codeToCopy('first\n\n')).toBe('first\n');
  });

  it('leaves text with no final line break as it is', () => {
    expect(codeToCopy('one line')).toBe('one line');
  });
});

describe('imageSize', () => {
  it('draws a diagram at twice its own size', () => {
    expect(imageSize('-8 -8 636.65 190')).toEqual({ width: 1274, height: 380 });
  });

  it('reads a view box written with commas', () => {
    expect(imageSize('0,0,100,50')).toEqual({ width: 200, height: 100 });
  });

  it('keeps the longest side within the limit', () => {
    expect(imageSize('0 0 8000 2000')).toEqual({ width: 8192, height: 2048 });
  });

  it('gives no size to a view box with no area or no numbers', () => {
    expect(imageSize('0 0 0 100')).toBeUndefined();
    expect(imageSize('')).toBeUndefined();
    expect(imageSize('0 0 wide tall')).toBeUndefined();
  });
});
