import { ChangeSet, EditorSelection, EditorState } from '@codemirror/state';
import { type DecorationSet, EditorView } from '@codemirror/view';
import { describe, expect, it } from 'vitest';
import type { PreviewEntry } from './bridge';
import { isLineStyle, livePreview, previewEffect, type PreviewHost } from './preview';

const host: PreviewHost = {
  draw: () => undefined,
  followLink: () => undefined,
  openPicture: () => undefined,
  codeColors: () => Promise.resolve(() => []),
};

/**
 * Lists the decorated ranges an editor state shows, as `from-to:class-or-widget`.
 * @param state The state.
 * @returns The ranges, in order.
 */
function shown(state: EditorState): string[] {
  const found: string[] = [];
  for (const source of state.facet(EditorView.decorations)) {
    if (typeof source === 'function') {
      // A plugin's decorations need a view: the code colors, which have tests of their own.
      continue;
    }

    const set = source as DecorationSet;
    set.between(0, state.doc.length, (from, to, decoration) => {
      const spec = decoration.spec as { class?: string; widget?: unknown };
      found.push(`${from}-${to}:${spec.class ?? (spec.widget === undefined ? 'hidden' : 'widget')}`);
    });
  }

  return found.sort();
}

/**
 * Makes a Live Preview state with a map drawn over it.
 * @param doc The text.
 * @param cursor Where the cursor is.
 * @param entries The map's entries.
 * @param changes The edits since the map's version.
 * @returns The state.
 */
function drawn(doc: string, cursor: number, entries: PreviewEntry[], changes?: ChangeSet): EditorState {
  const state = EditorState.create({ doc, selection: { anchor: cursor }, extensions: livePreview(host) });
  return state.update({ effects: previewEffect(state, entries, changes, host) }).state;
}

describe('previewEffect', () => {
  const text = 'Sow **beans** now.\n\nDone.';
  const bold: PreviewEntry[] = [
    ['s', 4, 13, 'bold'],
    ['h', 4, 6],
    ['h', 11, 13],
  ];

  it('hides syntax away from the cursor and keeps the style', () => {
    expect(shown(drawn(text, text.length, bold))).toEqual(['11-13:hidden', '4-13:cm-lp-bold', '4-6:hidden']);
  });

  it('shows the syntax on the line the cursor is on', () => {
    expect(shown(drawn(text, 0, bold))).toEqual(['4-13:cm-lp-bold']);
  });

  it('hides it again when the cursor leaves the line', () => {
    const state = drawn(text, 0, bold);
    const left = state.update({ selection: EditorSelection.cursor(text.length) }).state;
    expect(shown(left)).toContain('4-6:hidden');
  });

  it('maps entries forward through edits made since the map', () => {
    const typed = ChangeSet.of({ from: 0, insert: 'Then ' }, text.length);
    const doc = typed.apply(EditorState.create({ doc: text }).doc).toString();
    expect(shown(drawn(doc, doc.length, bold, typed))).toEqual(['16-18:hidden', '9-11:hidden', '9-18:cm-lp-bold']);
  });

  it('drops an entry an edit swallowed', () => {
    const deleted = ChangeSet.of({ from: 4, to: 13 }, text.length);
    const doc = deleted.apply(EditorState.create({ doc: text }).doc).toString();
    expect(shown(drawn(doc, doc.length, bold, deleted))).toEqual([]);
  });

  it('draws quotes on whole lines', () => {
    const quote = '> Frost\n> soon\n\nEnd';
    expect(shown(drawn(quote, quote.length, [['s', 0, 14, 'quote']]))).toEqual(['0-0:cm-lp-quote', '8-8:cm-lp-quote']);
  });

  it('keeps the heading size on a letter typed at its end, before the next map comes', () => {
    const heading = '# Seeds\n\nEnd';
    const before = drawn(heading, 7, [['s', 0, 7, 'h1']]);
    const typed = before.update({ changes: { from: 7, insert: 's' } }).state;
    expect(shown(typed)).toEqual(['0-0:cm-lp-h1']);
  });

  it('draws callouts on whole lines in the colors of their kind, and their title on its characters', () => {
    const callout = '> [!tip] Water early\n> daily\n\nEnd';
    const entries: PreviewEntry[] = [
      ['s', 0, 27, 'callout-tip'],
      ['s', 9, 20, 'callout-title'],
    ];
    expect(shown(drawn(callout, callout.length, entries))).toEqual([
      '0-0:cm-lp-callout cm-lp-callout-tip',
      '21-21:cm-lp-callout cm-lp-callout-tip',
      '9-20:cm-lp-callout-title',
    ]);
  });

  it('gives a wikilink and an unresolved one their own classes', () => {
    const doc = '[[Seed list]] and [[Missing]]\n';
    const entries: PreviewEntry[] = [
      ['s', 2, 11, 'wikilink', 'Seed%20list.md'],
      ['s', 20, 27, 'unresolved', 'Missing'],
    ];
    expect(shown(drawn(doc, doc.length, entries))).toEqual(['2-11:cm-lp-wikilink', '20-27:cm-lp-unresolved']);
  });

  it('carries a link address for Ctrl+click', () => {
    const state = drawn('[guide](guide.md)\n', 18, [['s', 1, 6, 'link', 'guide.md']]);
    const marks: (string | undefined)[] = [];
    for (const source of state.facet(EditorView.decorations)) {
      if (typeof source === 'function') {
        continue;
      }

      (source as DecorationSet).between(0, state.doc.length, (_from, _to, decoration) => {
        marks.push((decoration.spec as { attributes?: Record<string, string> }).attributes?.['data-href']);
      });
    }

    expect(marks).toEqual(['guide.md']);
  });

  it('draws tasks, bullets and widgets as replacements, with a block source style', () => {
    const list = '- [ ] Water\n- Dig\n\n---\nEnd';
    const entries: PreviewEntry[] = [
      ['h', 0, 2],
      ['t', 2, 5, 0],
      ['m', 12, 13],
      ['w', 19, 22, '<hr>', 1],
    ];
    expect(shown(drawn(list, list.length, entries))).toEqual([
      '0-2:hidden',
      '12-13:widget',
      '19-19:cm-lp-source',
      '19-22:widget',
      '2-5:widget',
    ]);
  });
});

describe('isLineStyle', () => {
  it('draws quotes and callouts on lines, and a callout title on characters', () => {
    expect(['quote', 'callout-note', 'callout-title', 'bold', 'h1', 'h6', 'h7'].map(isLineStyle)).toEqual([
      true,
      true,
      false,
      false,
      true,
      true,
      false,
    ]);
  });
});
