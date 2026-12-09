import { CompletionContext } from '@codemirror/autocomplete';
import { markdown } from '@codemirror/lang-markdown';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { completeLanguage, fenceLanguageAt, languageOptions } from './languages';

/** A few of the render package's languages, as completions. */
const options = languageOptions([
  { name: 'javascript', title: 'JavaScript' },
  { name: 'js', title: 'JavaScript' },
  { name: 'python', title: 'Python' },
  { name: 'py', title: 'Python' },
]);

/**
 * Makes an editor state with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @returns The state.
 */
function stateOf(marked: string): EditorState {
  return EditorState.create({
    doc: marked.replace('|', ''),
    selection: { anchor: marked.indexOf('|') },
    extensions: markdown(),
  });
}

/**
 * Finds the language being typed with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @returns What is typed of the language, or `undefined`.
 */
function typedAt(marked: string): string | undefined {
  return fenceLanguageAt(stateOf(marked), marked.indexOf('|'));
}

describe('fenceLanguageAt', () => {
  it('finds the language after an opening fence of backticks or tildes', () => {
    expect(typedAt('Beds:\n\n```py|')).toBe('py');
    expect(typedAt('~~~~c#|\nint rows;\n~~~~')).toBe('c#');
    expect(typedAt('   ```js|\n```')).toBe('js');
  });

  it('finds none after a closing fence, a bare fence, or inline backticks', () => {
    expect(typedAt('```\nrows = 4\n```py|')).toBeUndefined();
    expect(typedAt('```|')).toBeUndefined();
    expect(typedAt('Sow ```py|')).toBeUndefined();
  });
});

describe('completeLanguage', () => {
  it('lists the languages that start with what is typed, replacing it', async () => {
    const result = await completeLanguage(new CompletionContext(stateOf('```p|'), 4, false), async () => options);
    expect(result?.from).toBe(3);
    expect(result?.options.map((option) => option.label)).toEqual(['python', 'py']);
    expect(result?.options[0]?.detail).toBe('Python');
  });

  it('lists nothing when no language starts with it', async () => {
    expect(await completeLanguage(new CompletionContext(stateOf('```q|'), 4, false), async () => options)).toBeNull();
  });
});
