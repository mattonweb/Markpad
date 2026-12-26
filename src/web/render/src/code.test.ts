import { describe, expect, it } from 'vitest';
import { codeColorer, codeLanguages, languageOf } from './code';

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

describe('codeColorer', () => {
  it('places each color in the code, past the characters HTML escapes', async () => {
    const code = "if (a < b && c) return 'x';";
    const colors = (await codeColorer())(code, 'js');
    expect(colors.map(({ from, to, className }) => [code.slice(from, to), className])).toEqual([
      ['if', 'hljs-keyword'],
      ['return', 'hljs-keyword'],
      ["'x'", 'hljs-string'],
    ]);
  });

  it('gives none for a language it does not know', async () => {
    expect((await codeColorer())('Sow beans', 'gardening')).toEqual([]);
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
