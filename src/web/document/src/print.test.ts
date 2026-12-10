import { describe, expect, it } from 'vitest';
import { cssString, plainFooter } from './print';

describe('cssString', () => {
  it('quotes a plain file name as it is', () => {
    expect(cssString('garden-log.txt')).toBe('"garden-log.txt"');
  });

  it('escapes quotes, backslashes and control characters, so the name cannot end the rule', () => {
    expect(cssString('a"b\\c\nd')).toBe('"a\\22 b\\5c c\\a d"');
  });
});

describe('plainFooter', () => {
  it('puts the file name at the left and the page numbers at the right of the footer', () => {
    const rule = plainFooter('notes.txt');
    expect(rule).toContain('@bottom-left { content: "notes.txt";');
    expect(rule).toContain('@bottom-right { content: "Page " counter(page) " of " counter(pages);');
  });
});
