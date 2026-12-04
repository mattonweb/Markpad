// The messages between the page and the host (docs/SDD.md section 4.6), for the Read mode milestone 2 builds. The C#
// records in Markpad.Application.Desktop are the definition; until the schema export arrives with the generator in
// milestone 5, these types are kept in step with them by hand.

/** Identifies a tab. Every message about a document carries one. */
export type TabId = number;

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

/** The user pressed an app shortcut while the page had focus. */
export interface ShortcutMessage {
  readonly type: 'shortcut';
  readonly command: 'open';
}

/** A message the page sends. */
export type PageMessage = ReadyMessage | LinkActivatedMessage | VisibleRangeMessage | ShortcutMessage;

/** A tab's rendered HTML, to show in place of what the view shows now. */
export interface RenderedMessage {
  readonly type: 'rendered';
  readonly tabId: TabId;
  readonly version: number;
  readonly body: string;
}

/** Scrolls to the block holding a source offset, such as an outline heading's. */
export interface RevealMessage {
  readonly type: 'reveal';
  readonly tabId: TabId;
  readonly position: number;
}

/** A message the host sends. */
export type HostMessage = RenderedMessage | RevealMessage;
