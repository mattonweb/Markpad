import { EditorState } from '@codemirror/state';
import { EditorView } from '@codemirror/view';
import { describe, expect, it } from 'vitest';
import type { TabMode } from './bridge';
import { defaultPreferences, preferenceEffects, preferenceExtensions, type EditorPreferences } from './preferences';
import { spellChecked } from './spelling';

/**
 * Tells whether a state wraps long lines: CodeMirror's wrapping adds a class to the content element.
 * @param state The state.
 * @returns Whether it wraps.
 */
function wraps(state: EditorState): boolean {
  return state
    .facet(EditorView.contentAttributes)
    .some((attributes) => typeof attributes !== 'function' && attributes.class === 'cm-lineWrapping');
}

/**
 * Creates a tab's state with the settings' extensions.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The state.
 */
function stateWith(preferences: Partial<EditorPreferences>, mode: TabMode): EditorState {
  const extensions = preferenceExtensions({ ...defaultPreferences, ...preferences }, mode);
  return EditorState.create({ doc: 'Sow the beans in May.', extensions });
}

describe('preferences', () => {
  it('wraps Source when the settings wrap', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: true, spellCheck: false }, 'source'))).toBe(true);
  });

  it('does not wrap Source when the settings do not', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: false, spellCheck: false }, 'source'))).toBe(false);
  });

  it('always wraps Live Preview', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: false, spellCheck: false }, 'livePreview'))).toBe(true);
  });

  it('turns wrapping off in a kept state', () => {
    const state = stateWith({ lineNumbers: true, wordWrap: true, spellCheck: false }, 'plainText');

    const off = { ...defaultPreferences, lineNumbers: false, wordWrap: false, spellCheck: false };
    const changed = state.update({ effects: preferenceEffects(off, 'plainText') });

    expect(wraps(changed.state)).toBe(false);
  });

  it.each<[TabMode, boolean]>([
    ['livePreview', true],
    ['source', true],
    ['plainText', false],
    ['yaml', false],
    ['toml', false],
  ])('checks spelling in %s: %s', (mode, checked) => {
    const state = stateWith({ lineNumbers: true, wordWrap: true, spellCheck: true }, mode);

    expect(state.facet(spellChecked)).toBe(checked);
  });

  it('checks no spelling when the settings do not', () => {
    const state = stateWith({ lineNumbers: true, wordWrap: true, spellCheck: false }, 'source');

    expect(state.facet(spellChecked)).toBe(false);
  });

  it('turns spell checking on in a kept state', () => {
    const state = stateWith({ lineNumbers: true, wordWrap: true, spellCheck: false }, 'livePreview');

    const on = { ...defaultPreferences, lineNumbers: true, wordWrap: true, spellCheck: true };
    const changed = state.update({ effects: preferenceEffects(on, 'livePreview') });

    expect(changed.state.facet(spellChecked)).toBe(true);
  });

  it('turns a kept state dark', () => {
    const state = stateWith({ dark: false }, 'yaml');

    const changed = state.update({ effects: preferenceEffects({ ...defaultPreferences, dark: true }, 'yaml') });

    expect(changed.state.facet(EditorView.darkTheme)).toBe(true);
  });
});
