import { EditorState } from '@codemirror/state';
import { EditorView } from '@codemirror/view';
import { describe, expect, it } from 'vitest';
import type { TabMode } from './bridge';
import { preferenceEffects, preferenceExtensions, type EditorPreferences } from './preferences';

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
function stateWith(preferences: EditorPreferences, mode: TabMode): EditorState {
  return EditorState.create({ doc: 'Sow the beans in May.', extensions: preferenceExtensions(preferences, mode) });
}

describe('preferences', () => {
  it('wraps Source when the settings wrap', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: true }, 'source'))).toBe(true);
  });

  it('does not wrap Source when the settings do not', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: false }, 'source'))).toBe(false);
  });

  it('always wraps Live Preview', () => {
    expect(wraps(stateWith({ lineNumbers: true, wordWrap: false }, 'livePreview'))).toBe(true);
  });

  it('turns wrapping off in a kept state', () => {
    const state = stateWith({ lineNumbers: true, wordWrap: true }, 'plainText');

    const changed = state.update({ effects: preferenceEffects({ lineNumbers: false, wordWrap: false }, 'plainText') });

    expect(wraps(changed.state)).toBe(false);
  });
});
