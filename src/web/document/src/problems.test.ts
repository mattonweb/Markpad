import { diagnosticCount, forEachDiagnostic, lintGutter } from '@codemirror/lint';
import { EditorState } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import type { ProblemsMessage } from './bridge';
import { TabProblems } from './problems';

/** An invented seed order whose `packets` line lost its indent. */
const order = 'items:\n  - seed: Broad bean\n  packets: 1\n';

/**
 * Makes a problems message for the tab `beds`.
 * @param version The version the problems were found in.
 * @param from Where the one problem starts.
 * @param to Where it ends.
 * @returns The message.
 */
function found(version: number, from: number, to: number): ProblemsMessage {
  return { type: 'problems', tabId: 'beds', version, problems: [{ from, to, message: 'did not find expected key' }] };
}

/**
 * Applies a transaction spec to a state.
 * @param state The state.
 * @param problems The problems.
 * @param version The tab's version.
 * @param mode The tab's mode.
 * @returns The new state.
 */
function underlined(
  state: EditorState,
  problems: TabProblems,
  version: number,
  mode: 'yaml' | 'plainText',
): EditorState {
  return state.update(problems.underline(state, 'beds', version, mode)).state;
}

describe('TabProblems', () => {
  it('underlines the problems found in the version the tab has', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 41));
    const state = underlined(EditorState.create({ doc: order, extensions: lintGutter() }), problems, 4, 'yaml');
    const spans: [number, number, string][] = [];
    forEachDiagnostic(state, (diagnostic, from, to) => spans.push([from, to, diagnostic.message]));
    expect(spans).toEqual([[30, 41, 'did not find expected key']]);
  });

  it('gives each problem its line, which the list shows', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 41));
    const state = underlined(EditorState.create({ doc: order }), problems, 4, 'yaml');
    const lines: (string | undefined)[] = [];
    forEachDiagnostic(state, (diagnostic) => lines.push(diagnostic.source));
    expect(lines).toEqual(['Ln 3']);
  });

  it('clears the underlines when the problems are for another version', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 41));
    let state = underlined(EditorState.create({ doc: order }), problems, 4, 'yaml');
    state = underlined(state, problems, 5, 'yaml');
    expect(diagnosticCount(state)).toBe(0);
  });

  it('clears the underlines when the tab is shown as plain text', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 41));
    let state = underlined(EditorState.create({ doc: order }), problems, 4, 'yaml');
    state = underlined(state, problems, 4, 'plainText');
    expect(diagnosticCount(state)).toBe(0);
  });

  it('always gives a YAML tab the list, so a gutter marker left by a deleted range is cleared', () => {
    const problems = new TabProblems();
    problems.keep({ type: 'problems', tabId: 'beds', version: 5, problems: [] });
    expect(problems.underline(EditorState.create({ doc: order }), 'beds', 5, 'yaml')).not.toEqual({});
  });

  it('leaves a plain-text tab with no problems and no underlines alone', () => {
    const problems = new TabProblems();
    expect(problems.underline(EditorState.create({ doc: order }), 'beds', 1, 'plainText')).toEqual({});
  });

  it('keeps a problem past the end of a shorter text within it', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 400));
    const state = underlined(EditorState.create({ doc: order }), problems, 4, 'yaml');
    let end = -1;
    forEachDiagnostic(state, (_, __, to) => (end = to));
    expect(end).toBe(order.length);
  });

  it('forgets a closed tab', () => {
    const problems = new TabProblems();
    problems.keep(found(4, 30, 41));
    problems.forget('beds');
    expect(diagnosticCount(underlined(EditorState.create({ doc: order }), problems, 4, 'yaml'))).toBe(0);
  });
});
