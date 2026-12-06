// Offers the document's headings while a link to one is typed: after `](#` in a Markdown link, the anchor Markdig
// gives the heading, and after `[[#` in a wikilink, the heading's text, as Obsidian links a heading. The host sends
// the headings, with Markdig's anchors, so a link the editor completes is one the rendered page can follow.
import {
  autocompletion,
  type Completion,
  type CompletionContext,
  type CompletionResult,
} from '@codemirror/autocomplete';
import type { Extension } from '@codemirror/state';
import type { HeadingsMessage, TabId } from './bridge';

/** One heading a link can point to. */
export interface Heading {
  /** The heading's text, as the outline shows it. */
  readonly text: string;
  /** The anchor Markdig gives the heading, or an empty string when it gives none. */
  readonly anchor: string;
}

/** The heading part of a link the cursor is typing: which kind of link, and what is typed of it so far. */
export interface HeadingLink {
  readonly kind: 'link' | 'wikilink';
  readonly typed: string;
}

/** A Markdown link's anchor being typed, as `[text](#getting-st`. */
const linkAnchor = /\]\(#([^\s()#]*)$/u;

/** A wikilink's heading being typed, as `[[#Getting st`. */
const wikilinkHeading = /\[\[#([^\]|#[]*)$/u;

/** Each tab's headings, as the host last sent them. */
export class TabHeadings {
  private readonly byTab = new Map<TabId, readonly Heading[]>();

  /**
   * Keeps a tab's headings, in place of the ones it had.
   * @param message The host's message.
   */
  remember(message: HeadingsMessage): void {
    this.byTab.set(message.tabId, message.headings);
  }

  /**
   * Drops a closed tab's headings.
   * @param tabId The tab.
   */
  forget(tabId: TabId): void {
    this.byTab.delete(tabId);
  }

  /**
   * Gets a tab's headings.
   * @param tabId The tab.
   * @returns Its headings, or none before the host has sent any.
   */
  of(tabId: TabId): readonly Heading[] {
    return this.byTab.get(tabId) ?? [];
  }
}

/**
 * Finds the heading part of a link that ends at the cursor.
 * @param before The cursor line's text before the cursor.
 * @returns The link's kind and what is typed of the heading, or `undefined` when the cursor is not in one.
 */
export function headingLinkAt(before: string): HeadingLink | undefined {
  const link = linkAnchor.exec(before);
  if (link !== null) {
    return { kind: 'link', typed: link[1] ?? '' };
  }

  const wikilink = wikilinkHeading.exec(before);
  return wikilink === null ? undefined : { kind: 'wikilink', typed: wikilink[1] ?? '' };
}

/**
 * Lists the headings a link can take, in document order, keeping those whose text or anchor holds what is typed,
 * without regard to case. A Markdown link takes a heading's anchor, so a heading Markdig gives none is left out; a
 * wikilink takes its text, so two headings with the same text are offered once.
 * @param headings The document's headings.
 * @param link The link being typed.
 * @returns The completions.
 */
export function headingOptions(headings: readonly Heading[], link: HeadingLink): Completion[] {
  const typed = link.typed.toLowerCase();
  const matching = headings.filter(
    (heading) => heading.text.toLowerCase().includes(typed) || heading.anchor.includes(typed),
  );
  if (link.kind === 'link') {
    return matching
      .filter((heading) => heading.anchor !== '')
      .map((heading) => ({ label: heading.anchor, displayLabel: heading.text, detail: `#${heading.anchor}` }));
  }

  return [...new Set(matching.map((heading) => heading.text))].map((text) => ({ label: text }));
}

/**
 * Completes the heading part of the link at the cursor.
 * @param context What the editor asks about.
 * @param headings The document's headings.
 * @returns The completions, or `null` when the cursor is not in a link's heading part or no heading matches.
 */
export function completeHeading(context: CompletionContext, headings: readonly Heading[]): CompletionResult | null {
  const line = context.state.doc.lineAt(context.pos);
  const link = headingLinkAt(line.text.slice(0, context.pos - line.from));
  if (link === undefined) {
    return null;
  }

  const options = headingOptions(headings, link);
  return options.length === 0 ? null : { from: context.pos - link.typed.length, options, filter: false };
}

/**
 * Offers headings while a link to one is typed. It is the editor's only completion: Markdown's own, such as HTML
 * tags, stays off.
 * @param headings Gets the shown tab's headings.
 * @returns The extension.
 */
export function headingCompletion(headings: () => readonly Heading[]): Extension {
  return autocompletion({ override: [(context) => completeHeading(context, headings())], icons: false });
}
