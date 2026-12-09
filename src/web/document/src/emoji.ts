// Emoji suggestions (PRD EDIT-13): a colon and two characters of a shortcode, as `:seed`, list the shortcodes that
// start with what is typed, then those with a later word that does, each after its emoji; choosing one writes the
// whole shortcode, as `:seedling:`. Read mode and Live Preview draw it as the emoji. The host sends Markdig's table
// once each time the page loads, so the suggestions are exactly the shortcodes the renderer knows. Plain functions
// over CodeMirror's state, so they test without a browser.
import type { Completion, CompletionContext, CompletionResult } from '@codemirror/autocomplete';
import type { EmojiMessage } from './bridge';
import { insideCode } from './markers';

/**
 * A shortcode being typed: a colon after the start of the line, a space or an opening bracket or quote, then two
 * or more of the characters a shortcode holds. A colon after a word or a digit, as in `note:` or `10:30`, starts none.
 */
const typedShortcode = /(?:^|[\s([{"'])(:[\w+-]{2,})$/u;

/** The emoji shortcodes, as the host last sent them, made into the completion list once. */
export class EmojiShortcodes {
  private options: readonly Completion[] = [];

  /**
   * Keeps the host's shortcodes as completions, in place of any it had.
   * @param message The host's message.
   */
  remember(message: EmojiMessage): void {
    this.options = message.emoji.map(([code, emoji]) => ({ label: code, displayLabel: `${emoji}  ${code}` }));
  }

  /**
   * Gets the completions.
   * @returns Them, or none before the host has sent any.
   */
  all(): readonly Completion[] {
    return this.options;
  }
}

/**
 * Finds the shortcode being typed before the cursor.
 * @param before The cursor line's text before the cursor.
 * @returns What is typed of it, its colon included, or `undefined` when the cursor is not after one.
 */
export function shortcodeAt(before: string): string | undefined {
  return typedShortcode.exec(before)?.[1];
}

/**
 * Finds the shortcodes that match what is typed: those that start with it, then those with a later word, after an
 * underscore, that does. CodeMirror's own matching would also take codes that only hold the typed letters in order.
 * @param options The shortcodes, as completions.
 * @param typed What is typed, its colon included.
 * @returns The matches, in that order.
 */
export function matchShortcodes(options: readonly Completion[], typed: string): Completion[] {
  const start = typed.toLowerCase();
  const word = `_${start.slice(1)}`;
  const starting = options.filter((option) => option.label.startsWith(start));
  const later = options.filter((option) => !option.label.startsWith(start) && option.label.includes(word));
  return [...starting, ...later];
}

/**
 * Suggests the emoji shortcodes that match the one being typed, outside code.
 * @param context The completion request.
 * @param options The shortcodes, as completions.
 * @returns The suggestions, or `null` when no shortcode is being typed.
 */
export function completeEmoji(context: CompletionContext, options: readonly Completion[]): CompletionResult | null {
  const line = context.state.doc.lineAt(context.pos);
  const typed = shortcodeAt(line.text.slice(0, context.pos - line.from));
  if (typed === undefined || insideCode(context.state, context.pos, -1)) {
    return null;
  }

  const matches = matchShortcodes(options, typed);
  return matches.length === 0 ? null : { from: context.pos - typed.length, options: matches, filter: false };
}
