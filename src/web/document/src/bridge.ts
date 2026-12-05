// The messages between the page and the host (docs/SDD.md section 4.6). The C# records in
// Markpad.Application.Desktop are the definition; until the schema export arrives with the generator, these types are
// kept in step with them by hand.

/** Identifies a tab: the workspace's tab identifier, as 32 hexadecimal digits. */
export type TabId = string;

/** How a tab is shown. Live Preview arrives in milestone 6; until then the host sends `source` for it. */
export type TabMode = 'read' | 'source' | 'plainText';

/** One change, against the text before its batch: replace `from` to `to` with `insert`. */
export interface WireChange {
  readonly from: number;
  readonly to: number;
  readonly insert: string;
}

/** The page has loaded its scripts and can receive messages. */
export interface ReadyMessage {
  readonly type: 'ready';
}

/** The user clicked a link that is not an anchor in this document. */
export interface LinkActivatedMessage {
  readonly type: 'linkActivated';
  readonly tabId: TabId;
  readonly href: string;
}

/** The source offsets of the first and last blocks in view, after the view settles. */
export interface VisibleRangeMessage {
  readonly type: 'visibleRange';
  readonly tabId: TabId;
  readonly from: number;
  readonly to: number;
}

/** The app commands the page's keymap hands to the host, because they act on the window or the tab strip. */
export type ShortcutCommand =
  | 'open'
  | 'save'
  | 'saveAs'
  | 'newTab'
  | 'closeTab'
  | 'nextTab'
  | 'previousTab'
  | 'toggleMode';

/** The user pressed an app shortcut while the page had focus. */
export interface ShortcutMessage {
  readonly type: 'shortcut';
  readonly command: ShortcutCommand;
}

/** One batch of edits, made against `baseVersion`; the text is then at `version`, one more. */
export interface ChangesMessage {
  readonly type: 'changes';
  readonly tabId: TabId;
  readonly baseVersion: number;
  readonly version: number;
  readonly changes: readonly WireChange[];
}

/** Every edit before this one has been sent: the answer to `flush`. */
export interface FlushedMessage {
  readonly type: 'flushed';
  readonly tabId: TabId;
  readonly version: number;
}

/** Where the cursor is and the first line in view, after the user pauses (PRD SESS-1). */
export interface ViewStateMessage {
  readonly type: 'viewState';
  readonly tabId: TabId;
  readonly cursor: number;
  readonly scrollTop: number;
}

/** A message the page sends. */
export type PageMessage =
  | ReadyMessage
  | LinkActivatedMessage
  | VisibleRangeMessage
  | ShortcutMessage
  | ChangesMessage
  | FlushedMessage
  | ViewStateMessage;

/** A tab's rendered HTML, to show in place of what the view shows now. */
export interface RenderedMessage {
  readonly type: 'rendered';
  readonly tabId: TabId;
  readonly version: number;
  readonly body: string;
}

/** Scrolls to the block or line holding a source offset, such as an outline heading's. */
export interface RevealMessage {
  readonly type: 'reveal';
  readonly tabId: TabId;
  readonly position: number;
}

/** A tab's whole text, for a tab the page does not hold yet or one whose text the host replaced. */
export interface LoadMessage {
  readonly type: 'load';
  readonly tabId: TabId;
  readonly version: number;
  readonly mode: TabMode;
  readonly text: string;
  readonly cursor: number;
  readonly scrollTop: number;
}

/** Shows a tab the page holds, in a mode. */
export interface SelectMessage {
  readonly type: 'select';
  readonly tabId: TabId;
  readonly mode: TabMode;
}

/** Forgets a closed tab. */
export interface CloseMessage {
  readonly type: 'close';
  readonly tabId: TabId;
}

/** Sends any edits not yet sent, then answers `flushed`: the host asks before every save. */
export interface FlushMessage {
  readonly type: 'flush';
  readonly tabId: TabId;
}

/** A message the host sends. */
export type HostMessage =
  | RenderedMessage
  | RevealMessage
  | LoadMessage
  | SelectMessage
  | CloseMessage
  | FlushMessage;
