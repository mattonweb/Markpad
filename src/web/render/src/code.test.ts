import { describe, expect, it } from 'vitest';
import { languageOf } from './code';

describe('languageOf', () => {
  it('reads the language Markdig names in the class', () => {
    expect(languageOf('language-python')).toBe('python');
  });

  it('reads it among other classes, in lower case', () => {
    expect(languageOf('hljs language-CSharp')).toBe('csharp');
  });

  it('gives nothing when no language is named', () => {
    expect(languageOf('')).toBeUndefined();
  });
});
