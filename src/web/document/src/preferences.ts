// The user's editor settings that the editor applies itself: line numbers, wrapping, spell checking and the light or
// dark theme. Each sits in a compartment of every tab's state, so a change reaches every tab without rebuilding it. The
// font comes through the style sheet.
import { Compartment, type Extension, type StateEffect } from '@codemirror/state';
import { EditorView, lineNumbers } from '@codemirror/view';
import type { TabMode } from './bridge';
import { spellChecking } from './spelling';
import { themeFor } from './theme';

/** The user's editor settings that the editor itself applies. */
export interface EditorPreferences {
  readonly lineNumbers: boolean;
  readonly wordWrap: boolean;
  readonly spellCheck: boolean;

  /** Whether the page is dark, which the page itself sees rather than the host's message. */
  readonly dark: boolean;
}

/** The settings until the host sends its own: line numbers and wrapping on, as Markpad's defaults are, and spelling
 * off until the host says its checker is there. */
export const defaultPreferences: EditorPreferences = {
  lineNumbers: true,
  wordWrap: true,
  spellCheck: false,
  dark: false,
};

/** Line numbers, when the settings show them. Live Preview's style sheet hides them (PRD LIVE-6). */
const gutter = new Compartment();

/** Wrapping long lines, when the settings wrap them. Live Preview always wraps, as the rendered view does. */
const wrapping = new Compartment();

/** Spell checking, in Live Preview and Source when the settings check spelling (PRD EDIT-15). */
const spelling = new Compartment();

/** The light or dark theme (PRD UI-1). */
const theme = new Compartment();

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
 * Gets spell checking for a mode: in Live Preview and Source, which hold prose, when the settings check spelling.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The extension, or nothing.
 */
function spellingFor(preferences: EditorPreferences, mode: TabMode): Extension {
  return preferences.spellCheck && (mode === 'livePreview' || mode === 'source') ? spellChecking() : [];
}

/**
 * Gets the extensions a new tab's state starts with.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The compartments, filled.
 */
export function preferenceExtensions(preferences: EditorPreferences, mode: TabMode): Extension[] {
  return [
    gutter.of(gutterFor(preferences)),
    wrapping.of(wrappingFor(preferences, mode)),
    spelling.of(spellingFor(preferences, mode)),
    theme.of(themeFor(preferences.dark)),
  ];
}

/**
 * Gets the effects that apply the settings to a tab's state, after they changed or the tab's mode did.
 * @param preferences The settings.
 * @param mode The tab's mode.
 * @returns The effects.
 */
export function preferenceEffects(preferences: EditorPreferences, mode: TabMode): StateEffect<unknown>[] {
  return [
    gutter.reconfigure(gutterFor(preferences)),
    wrapping.reconfigure(wrappingFor(preferences, mode)),
    spelling.reconfigure(spellingFor(preferences, mode)),
    theme.reconfigure(themeFor(preferences.dark)),
  ];
}
