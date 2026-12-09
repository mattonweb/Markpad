import { markdown } from '@codemirror/lang-markdown';
import { EditorSelection, EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { activeFormats, format, headingLevelAt, type FormatCommand } from './formatting';

/**
 * Runs a command over a text with a selection marked by `[` and `]`, or a cursor marked by `|`.
 * @param marked The text with its selection marked.
 * @param command The command.
 * @returns The text after, with its selection marked the same way.
 */
function run(marked: string, command: FormatCommand): string {
  const cursor = marked.indexOf('|');
  const anchor = cursor >= 0 ? cursor : marked.indexOf('[');
  const doc = cursor >= 0 ? marked.replace('|', '') : marked.replace('[', '').replace(']', '');
  const head = cursor >= 0 ? cursor : marked.indexOf(']') - 1;
  const state = EditorState.create({ doc, selection: EditorSelection.range(anchor, head) });
  const spec = format(state, command);
  const after = spec === null ? state : state.update(spec).state;
  const main = after.selection.main;
  const text = after.doc.toString();
  return main.empty
    ? text.slice(0, main.head) + '|' + text.slice(main.head)
    : text.slice(0, main.from) + '[' + text.slice(main.from, main.to) + ']' + text.slice(main.to);
}

describe('format', () => {
  it('makes the word at the cursor bold, and plain again', () => {
    expect(run('Sow be|ans now.', 'bold')).toBe('Sow **be|ans** now.');
    expect(run('Sow **be|ans** now.', 'bold')).toBe('Sow be|ans now.');
  });

  it('makes a selection italic without taking it for bold', () => {
    expect(run('Sow [beans] now.', 'italic')).toBe('Sow *[beans]* now.');
    expect(run('Sow **[beans]** now.', 'italic')).toBe('Sow ***[beans]*** now.');
    expect(run('Sow *[beans]* now.', 'italic')).toBe('Sow [beans] now.');
  });

  it('inserts a pair of markers where there is no word', () => {
    expect(run('Sow | now.', 'code')).toBe('Sow `|` now.');
  });

  it('sets, changes and removes a heading', () => {
    expect(run('Seed |plan', 'heading2')).toBe('## Seed |plan');
    expect(run('## Seed |plan', 'heading3')).toBe('### Seed |plan');
    expect(run('### Seed |plan', 'heading3')).toBe('Seed |plan');
  });

  it('puts the cursor after a marker it starts an empty line with', () => {
    expect(run('Beds\n|', 'heading2')).toBe('Beds\n## |');
    expect(run('|', 'taskList')).toBe('- [ ] |');
    expect(run('# Seed |plan', 'paragraph')).toBe('Seed |plan');
  });

  it('turns lines into a list and back', () => {
    expect(run('[Beans\nPeas]', 'bulletList')).toBe('- [Beans\n- Peas]');
    expect(run('[- Beans\n- Peas]', 'bulletList')).toBe('[Beans\nPeas]');
    expect(run('[- Beans\n- Peas]', 'numberedList')).toBe('[1. Beans\n2. Peas]');
    expect(run('  - Bea|ns', 'taskList')).toBe('  - [ ] Bea|ns');
  });

  it('quotes a line and unquotes it', () => {
    expect(run('Fro|st soon', 'quote')).toBe('> Fro|st soon');
    expect(run('> Fro|st soon', 'quote')).toBe('Fro|st soon');
  });

  it('makes a link from the selection and selects its address', () => {
    expect(run('See [the guide] now.', 'link')).toBe('See [the guide]([https://]) now.');
  });

  it('inserts a link to fill in, with its address selected', () => {
    expect(run('Go | now', 'link')).toBe('Go [link]([https://]) now');
  });

  it('inserts a table after the line, with a blank line between', () => {
    expect(run('Be|ds', 'table')).toBe('Beds\n\n| [Column] | Column |\n| ------ | ------ |\n|        |        |\n');
  });

  it('puts a table on an empty line under text after a blank line, and on one under a blank line in place', () => {
    expect(run('Beds\n|', 'table')).toBe('Beds\n\n| [Column] | Column |\n| ------ | ------ |\n|        |        |\n');
    expect(run('Beds\n\n|\nRows', 'table')).toBe(
      'Beds\n\n| [Column] | Column |\n| ------ | ------ |\n|        |        |\n\nRows',
    );
  });

  it('inserts a table of the size the picker chose, kept within its largest', () => {
    const insert = (columns: number, rows: number): string | undefined => {
      const spec = format(EditorState.create({ doc: '' }), 'table', { columns, rows });
      return spec === null ? undefined : EditorState.create({ doc: '' }).update(spec).state.doc.toString();
    };
    expect(insert(3, 1)).toBe('| Column | Column | Column |\n| ------ | ------ | ------ |\n');
    expect(insert(1, 3)).toBe('| Column |\n| ------ |\n|        |\n|        |\n');
    expect(insert(20, 0)?.split('\n')[0]?.split('Column')).toHaveLength(9);
  });

  it('fences the selected lines as code', () => {
    expect(run('[rows = 4]', 'codeBlock')).toBe('```\n[rows = 4]\n```');
    expect(run('|', 'codeBlock')).toBe('```\n|\n```\n');
  });
});

describe('headingLevelAt', () => {
  it('gives the level of the heading the cursor is on', () => {
    const state = EditorState.create({ doc: '### Planting\nRows of beans', selection: { anchor: 5 } });
    expect(headingLevelAt(state)).toBe(3);
  });

  it('gives 0 for a line that is not a heading', () => {
    const state = EditorState.create({ doc: '# Garden\n#hashtag and rows', selection: { anchor: 12 } });
    expect(headingLevelAt(state)).toBe(0);
  });
});

describe('activeFormats', () => {
  /**
   * Gets the formats at a cursor marked by `|`, in Markdown as the editor parses it.
   * @param marked The text with its cursor marked.
   * @returns The formats, sorted.
   */
  function formatsAt(marked: string): string[] {
    const cursor = marked.indexOf('|');
    const extensions = [markdown()];
    const state = EditorState.create({ doc: marked.replace('|', ''), selection: { anchor: cursor }, extensions });
    return activeFormats(state).sort();
  }

  it('finds bold anywhere inside it, with italic inside that', () => {
    expect(formatsAt('Sow **two *ro|ws* of** beans')).toEqual(['bold', 'italic']);
  });

  it('finds code', () => {
    expect(formatsAt('Run `d|ig` first')).toEqual(['code']);
  });

  it('finds nothing in plain text', () => {
    expect(formatsAt('Sow **beans** n|ow')).toEqual([]);
  });

  it('finds a bullet list item, but not a task as a bullet', () => {
    expect(formatsAt('- Bea|ns')).toEqual(['bulletList']);
    expect(formatsAt('- [ ] Bea|ns')).toEqual(['taskList']);
  });

  it('finds an indented numbered item', () => {
    expect(formatsAt('1. Beans\n   2. Pe|as')).toEqual(['numberedList']);
  });

  it('finds a quote', () => {
    expect(formatsAt('> Rows of **bea|ns**')).toEqual(['bold', 'quote']);
  });
});
