// The user's editor settings that the editor applies itself: line numbers and wrapping. Each sits in a compartment
// of every tab's state, so a change reaches every tab without rebuilding it. The font comes through the style sheet.
import { Compartment, type Extension, type StateEffect } from '@codemirror/state';
import { EditorView, lineNumbers } from '@codemirror/view';
import type { TabMode } from './bridge';

/** The user's editor settings that the editor itself applies. */
export interface EditorPreferences {
  readonly lineNumbers: boolean;
  readonly wordWrap: boolean;
}

/** The settings until the host sends its own: both on, as Markpad's defaults are. */
export const defaultPreferences: EditorPreferences = { lineNumbers: true, wordWrap: true };

/** Line numbers, when the settings show them. Live Preview's style sheet hides them (PRD LIVE-6). */
const gutter = new Compartment();

/** Wrapping long lines, when the settings wrap them. Live Preview always wraps, as the rendered view does. */
const wrapping = new Compartment();

/**
 * Gets the line numbers, when the settings show them.
 * @param preferences The settings.
 * @returns The extension, or nothing.
 */
function gutterFor(preferences: EditorPreferences): Extension {
  return preferences.lineNumbers ? lineNumbers() : [];
}

/**
 * Gets line wrapping for a mode: always in Live Preview, otherwise as the settings say.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The extension, or nothing.
 */
function wrappingFor(preferences: EditorPreferences, mode: TabMode): Extension {
  return preferences.wordWrap || mode === 'livePreview' ? EditorView.lineWrapping : [];
}

/**
 * Gets the extensions a new tab's state starts with.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The compartments, filled.
 */
export function preferenceExtensions(preferences: EditorPreferences, mode: TabMode): Extension[] {
  return [gutter.of(gutterFor(preferences)), wrapping.of(wrappingFor(preferences, mode))];
}

/**
 * Gets the effects that apply the settings to a tab's state, after they changed or the tab's mode did.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The effects.
 */
export function preferenceEffects(preferences: EditorPreferences, mode: TabMode): StateEffect<unknown>[] {
  return [gutter.reconfigure(gutterFor(preferences)), wrapping.reconfigure(wrappingFor(preferences, mode))];
}
