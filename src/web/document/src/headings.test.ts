import { CompletionContext } from '@codemirror/autocomplete';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { TabId } from './bridge';
import { completeHeading, headingLinkAt, headingOptions, TabHeadings, type Heading } from './headings';

/** An invented document's headings, as the host sends them. */
const headings: readonly Heading[] = [
  { text: 'Getting started', anchor: 'getting-started' },
  { text: 'Planting bulbs', anchor: 'planting-bulbs' },
  { text: 'Planting bulbs', anchor: 'planting-bulbs-1' },
  { text: '!!!', anchor: '' },
];

/**
 * Asks for completions with the cursor where a bar marks it.
 * @param marked The text with its cursor marked by `|`.
 * @returns The completions' labels and where they start, or `null` for none.
 */
function complete(marked: string): { from: number; labels: string[] } | null {
  const cursor = marked.indexOf('|');
  const state = EditorState.create({ doc: marked.replace('|', ''), selection: { anchor: cursor } });
  const result = completeHeading(new CompletionContext(state, cursor, false), headings);
  return result === null ? null : { from: result.from, labels: result.options.map((option) => option.label) };
}

describe('headingLinkAt', () => {
  it('finds the anchor typed after ](#', () => {
    expect(headingLinkAt('See [the plan](#plant')).toEqual({ kind: 'link', typed: 'plant' });
  });

  it('finds the heading typed after [[#', () => {
    expect(headingLinkAt('See [[#Planting b')).toEqual({ kind: 'wikilink', typed: 'Planting b' });
  });

  it('finds nothing outside a link, after a link to another file, or once the link is closed', () => {
    expect(headingLinkAt('A plain # heading')).toBeUndefined();
    expect(headingLinkAt('See [the plan](plan.md#plant')).toBeUndefined();
    expect(headingLinkAt('See [the plan](#planting-bulbs) and')).toBeUndefined();
    expect(headingLinkAt('See [[#Planting bulbs]] and')).toBeUndefined();
  });
});

describe('headingOptions', () => {
  it('offers anchors for a Markdown link, in document order, leaving out a heading with none', () => {
    const options = headingOptions(headings, { kind: 'link', typed: '' });
    expect(options.map((option) => option.label)).toEqual(['getting-started', 'planting-bulbs', 'planting-bulbs-1']);
    expect(options[0]?.displayLabel).toBe('Getting started');
  });

  it('offers each heading text once for a wikilink', () => {
    const options = headingOptions(headings, { kind: 'wikilink', typed: '' });
    expect(options.map((option) => option.label)).toEqual(['Getting started', 'Planting bulbs', '!!!']);
  });

  it('keeps headings whose text or anchor holds what is typed, without regard to case', () => {
    expect(headingOptions(headings, { kind: 'wikilink', typed: 'START' }).map((option) => option.label)).toEqual([
      'Getting started',
    ]);
    expect(headingOptions(headings, { kind: 'link', typed: 'bulbs-1' }).map((option) => option.label)).toEqual([
      'planting-bulbs-1',
    ]);
  });
});

describe('completeHeading', () => {
  it('replaces what is typed of the anchor', () => {
    expect(complete('Read [this](#get|) first')).toEqual({ from: 13, labels: ['getting-started'] });
  });

  it('offers nothing where no heading matches, or outside a link', () => {
    expect(complete('Read [this](#roses|)')).toBeNull();
    expect(complete('Plain text|')).toBeNull();
  });
});

describe('TabHeadings', () => {
  it('keeps each tab its own headings, and none once it closes', () => {
    const tabs = new TabHeadings();
    const tab = 'a1' as TabId;
    tabs.remember({ type: 'headings', tabId: tab, headings });
    expect(tabs.of(tab)).toBe(headings);
    expect(tabs.of('b2' as TabId)).toEqual([]);
    tabs.forget(tab);
    expect(tabs.of(tab)).toEqual([]);
  });
});
