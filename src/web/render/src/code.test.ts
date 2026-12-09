import { describe, expect, it } from 'vitest';
import { codeLanguages, languageOf } from './code';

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

describe('codeLanguages', () => {
  it('lists highlight.js names, the languages drawn elsewhere, then the aliases, each with its language', async () => {
    const languages = await codeLanguages();
    expect(languages).toContainEqual({ name: 'python', title: 'Python' });
    expect(languages).toContainEqual({ name: 'py', title: 'Python' });
    expect(languages).toContainEqual({ name: 'mermaid', title: 'Mermaid' });
    const names = languages.map((language) => language.name);
    expect(new Set(names).size).toBe(names.length);
    expect(names.indexOf('python')).toBeLessThan(names.indexOf('patch'));
    expect(names.indexOf('mermaid')).toBeLessThan(names.indexOf('py'));
  });
});
