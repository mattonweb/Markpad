import { describe, expect, it } from 'vitest';
import { mermaidTheme } from './diagrams';

describe('mermaidTheme', () => {
  it('draws dark on screen when the page is dark', () => {
    expect(mermaidTheme('screen', true)).toBe('dark');
  });

  it('draws light on screen when the page is light', () => {
    expect(mermaidTheme('screen', false)).toBe('default');
  });

  it('draws light for printing, even when the page is dark', () => {
    expect(mermaidTheme('print', true)).toBe('default');
  });
});
