// What the editor asks of the host, which the page provides by sending messages (docs/SDD.md section 4.5).
import type { Completion } from '@codemirror/autocomplete';
import type { TabId, WireChange } from './bridge';
import type { ActiveFormat } from './formatting';
import type { Heading } from './headings';
import type { PageImage } from './images';
import type { PreviewHost } from './preview';
import type { SpellingHost } from './spelling';
import type { TextStatus } from './status';

/** What the editor tells the host, and what Live Preview asks of the page. */
export interface EditorHost extends PreviewHost, SpellingHost {
  /** Sends one batch of edits, made against `baseVersion`. */
  sendChanges(tabId: TabId, baseVersion: number, version: number, changes: WireChange[]): void;

  /** Sends where the cursor is and the first line in view. */
  sendViewState(tabId: TabId, cursor: number, scrollTop: number): void;

  /** Sends the first and last offsets in view, for the outline and for Live Preview's map. */
  sendVisibleRange(tabId: TabId, from: number, to: number): void;

  /** Asks the host to map a Live Preview tab now, after its waiting edits. */
  sendMapNow(tabId: TabId): void;

  /** Sends an image the user pasted, for the host to save. */
  sendImage(tabId: TabId, image: PageImage): void;

  /**
   * Sends files dropped on a tab with their paths, so the host links each where it is (PRD IMG-11).
   * @param tabId The tab.
   * @param files The files.
   * @returns Whether they were sent: false without WebView2, which alone carries a file's path.
   */
  sendFiles(tabId: TabId, files: readonly File[]): boolean;

  /** Asks the host for an image file to insert, when the user chooses Image in the right-click menu. */
  sendPickImage(tabId: TabId): void;

  /** Sends a paste's HTML and plain text, for the host to write as Markdown and insert. */
  sendPaste(tabId: TabId, html: string, text: string): void;

  /** Sends the cursor line's heading level, 0 for none, and the formats the cursor is in, for the toolbar. */
  sendBlock(tabId: TabId, heading: number, formats: readonly ActiveFormat[]): void;

  /** Sends the cursor's line and column and the word counts, for the status bar. */
  sendStatus(tabId: TabId, status: TextStatus): void;

  /** Gets a tab's headings, as the host last sent them, for completing links to them. */
  headingsOf(tabId: TabId): readonly Heading[];

  /**
   * Gets the emoji shortcodes the host sent, as completions.
   * @returns Them, or none before the host has sent any.
   */
  emojiOptions(): readonly Completion[];

  /**
   * Gets the languages a fenced code block can name, as completions, loading highlight.js the first time.
   * @returns Them.
   */
  languageOptions(): Promise<readonly Completion[]>;
}
