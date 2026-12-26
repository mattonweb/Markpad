// The messages between the page and the host (docs/SDD.md section 4.6). The C# records in
// Markpad.Application.Desktop are the definition; until the schema export arrives with the generator, these types are
// kept in step with them by hand.

/** Identifies a tab: the workspace's tab identifier, as 32 hexadecimal digits. */
export type TabId = string;

/** How a tab is shown: the three Markdown modes, plain text, or a data file's syntax colored. */
export type TabMode = 'read' | 'livePreview' | 'source' | 'plainText' | 'yaml' | 'toml';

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

/** The user clicked a link that is not an anchor in this document, or any link in a linked note's preview. */
export interface LinkActivatedMessage {
  readonly type: 'linkActivated';
  readonly tabId: TabId;
  readonly href: string;
  /** For a link in a preview, the request the preview answered: its address leads from the linked note. */
  readonly preview?: number;
}

/** The pointer rests on a link: asks for a preview of the note it leads to (docs/SDD.md sections 12.23, 12.38). */
export interface PreviewLinkMessage {
  readonly type: 'previewLink';
  readonly tabId: TabId;
  readonly href: string;
  /** The request's number, which the answer carries. */
  readonly request: number;
  /** For a link inside a preview, the request that preview answered, since the link leads from its note. */
  readonly preview?: number;
}

/** The user right-clicked a word the editor checks: asks whether it is misspelled (PRD EDIT-15). */
export interface CheckWordMessage {
  readonly type: 'checkWord';
  readonly word: string;
  /** The request's number, which the answer carries. */
  readonly request: number;
}

/** Asks which of the words in view are misspelled, each sent once, so the editor can underline them. */
export interface CheckWordsMessage {
  readonly type: 'checkWords';
  readonly words: readonly string[];
  /** The request's number, which the answer carries. */
  readonly request: number;
}

/** The user chose Add to dictionary for a misspelled word in the right-click menu. */
export interface AddWordMessage {
  readonly type: 'addWord';
  readonly word: string;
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
  | 'toggleMode'
  | 'toggleSource'
  | 'settings'
  | 'print'
  | 'zoomIn'
  | 'zoomOut';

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

/**
 * A tab's undo history as CodeMirror writes it, with the length of the text it belongs to, for a tab moving to another
 * window. The host passes it on untouched.
 */
export interface EditHistory {
  readonly length: number;
  readonly field: unknown;
}

/** Every edit before this one has been sent: the answer to `flush`, with the undo history when it asked. */
export interface FlushedMessage {
  readonly type: 'flushed';
  readonly tabId: TabId;
  readonly version: number;
  readonly history?: EditHistory;
}

/** Where the cursor is and the first line in view, after the user pauses (PRD SESS-1). */
export interface ViewStateMessage {
  readonly type: 'viewState';
  readonly tabId: TabId;
  readonly cursor: number;
  readonly scrollTop: number;
}

/** The cursor left a line the newest Live Preview map does not cover yet: map now, without the pause. */
export interface MapNowMessage {
  readonly type: 'mapNow';
  readonly tabId: TabId;
}

/** An image the user pasted or dropped, for the host to save in the attachment folder (PRD IMG-9). */
export interface ImageInsertedMessage {
  readonly type: 'imageInserted';
  readonly tabId: TabId;
  readonly name: string | null;
  readonly contentType: string;
  readonly data: string;
}

/** The cursor's line and column and the word counts, for the status bar (PRD EDIT-9). */
export interface SelectionMessage {
  readonly type: 'selection';
  readonly tabId: TabId;
  readonly line: number;
  readonly column: number;
  readonly words: number;
  readonly selectedWords: number | null;
}

/** The user chose Image in the right-click menu, for the host to ask for an image file and insert it (PRD IMG-9). */
export interface PickImageMessage {
  readonly type: 'pickImage';
  readonly tabId: TabId;
}

/** The user pasted HTML, for the host to write as Markdown and insert at the cursor. */
export interface PasteMessage {
  readonly type: 'paste';
  readonly tabId: TabId;
  readonly html: string;
  readonly text: string;
}

/** The cursor line's heading level and the formats the cursor is in, after either changes, for the toolbar. */
export interface BlockMessage {
  readonly type: 'block';
  readonly tabId: TabId;
  /** The heading level, 1 to 6, or 0 for none. */
  readonly heading: number;
  /** The formats, by their commands' names: bold, italic, code, bulletList, numberedList, taskList, quote. */
  readonly formats: readonly string[];
}

/** The print copy is laid out, with its images loaded and its drawings drawn: the answer to `print`. */
export interface PrintReadyMessage {
  readonly type: 'printReady';
}

/**
 * A rich-text copy for the host to write to the clipboard (PRD EXP-5): of a selection in Read mode, or of the whole
 * document, as the answer to `copyRichText`. An answer with no HTML says the copy could not be made.
 */
export interface RichTextMessage {
  readonly type: 'richText';
  readonly html: string;
  readonly text: string;
  /** Whether it is the whole document, which the host says it copied. */
  readonly document: boolean;
}

/**
 * A diagram the user chose to save from the viewer (PRD NAV-5), for the host to ask where and write. Empty data says
 * the file could not be made.
 */
export interface SaveDiagramMessage {
  readonly type: 'saveDiagram';
  readonly tabId: TabId;
  readonly format: 'png' | 'svg';
  /** The file's bytes, as base64. */
  readonly data: string;
}

/** What the page was doing when it caught an error, as the log names it: fixed words, so no document text gets in. */
export type CaughtWhile =
  | 'drawing a diagram'
  | 'copying a diagram'
  | 'saving a diagram'
  | 'copying code'
  | 'loading the code colors'
  | 'copying a document'
  | 'copying a selection'
  | 'copying an image'
  | 'pasting an image'
  | 'opening an image'
  | 'restoring undo history'
  | 'running the editor';

/** An error the page's scripts threw, for the host's log: its kind and frames, never its message. */
export interface PageErrorMessage {
  readonly type: 'pageError';
  readonly name: string;
  readonly frames: readonly string[];

  /** What the page was doing when it caught the error; left out for an error nothing caught. */
  readonly doing?: CaughtWhile;
}

/** A message the page sends. */
export type PageMessage =
  | ReadyMessage
  | LinkActivatedMessage
  | PreviewLinkMessage
  | CheckWordMessage
  | CheckWordsMessage
  | AddWordMessage
  | VisibleRangeMessage
  | ShortcutMessage
  | ChangesMessage
  | FlushedMessage
  | ViewStateMessage
  | BlockMessage
  | SelectionMessage
  | MapNowMessage
  | ImageInsertedMessage
  | PickImageMessage
  | PasteMessage
  | PrintReadyMessage
  | RichTextMessage
  | SaveDiagramMessage
  | PageErrorMessage;

/** A tab's rendered HTML, to show in place of what the view shows now. */
export interface RenderedMessage {
  readonly type: 'rendered';
  readonly tabId: TabId;
  readonly version: number;
  readonly body: string;
}

/**
 * The answer to `previewLink`: the note's name, its rendered HTML, and the anchor of the heading or block to scroll
 * to, empty for the top. An empty body means the link has no preview.
 */
export interface LinkPreviewMessage {
  readonly type: 'linkPreview';
  readonly request: number;
  readonly title: string;
  readonly anchor: string;
  readonly body: string;
}

/** The answer to `checkWord`: whether the word is misspelled, and the words to write instead, best first. */
export interface SpellingMessage {
  readonly type: 'spelling';
  readonly request: number;
  readonly misspelled: boolean;
  readonly suggestions: readonly string[];
}

/** The answer to `checkWords`: the words that are misspelled. */
export interface MisspelledWordsMessage {
  readonly type: 'misspelledWords';
  readonly request: number;
  readonly words: readonly string[];
}

/**
 * Ctrl going down or up while the window's own controls, not the page, have the keyboard, so pressing it with the
 * pointer still over a link in the editor shows the link's preview.
 */
export interface CtrlMessage {
  readonly type: 'ctrl';
  readonly down: boolean;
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
  readonly history?: EditHistory;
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

/**
 * Sends any edits not yet sent, then answers `flushed`: the host asks before every save, and with `history` before a
 * tab moves to another window.
 */
export interface FlushMessage {
  readonly type: 'flush';
  readonly tabId: TabId;
  readonly history?: boolean;
}

/**
 * One Live Preview entry, as a short array: a style with its kind and, for a link, its address; hidden syntax; a
 * bullet; a task's box, checked (1) or not (0); a widget's HTML, inline (0) or a whole block (1).
 */
export type PreviewEntry =
  | readonly ['s', number, number, string, string?]
  | readonly ['h', number, number]
  | readonly ['m', number, number]
  | readonly ['t', number, number, number]
  | readonly ['w', number, number, string, number];

/** A tab's Live Preview map, made from the text at `version`, covering `from` to `to` (docs/SDD.md section 4.4). */
export interface LivePreviewMapMessage {
  readonly type: 'livePreviewMap';
  readonly tabId: TabId;
  readonly version: number;
  readonly from: number;
  readonly to: number;
  readonly entries: readonly PreviewEntry[];
}

/** One place where a data file's text breaks its syntax: offsets into the text, and the parser's words. */
export interface SyntaxProblem {
  readonly from: number;
  readonly to: number;
  readonly message: string;
}

/** A YAML or TOML tab's syntax problems, found in the text at `version`, for the editor to underline (PRD PLAIN-7). */
export interface ProblemsMessage {
  readonly type: 'problems';
  readonly tabId: TabId;
  readonly version: number;
  readonly problems: readonly SyntaxProblem[];
}

/** A tab's headings, with the anchors Markdig gives them, which the editor offers while a link to one is typed. */
export interface HeadingsMessage {
  readonly type: 'headings';
  readonly tabId: TabId;
  readonly headings: readonly { readonly text: string; readonly anchor: string }[];
}

/** The emoji shortcodes the editor suggests after a colon (PRD EDIT-13), each as its code and its emoji. */
export interface EmojiMessage {
  readonly type: 'emoji';
  readonly emoji: readonly (readonly [string, string])[];
}

/** Opens or closes the list of the shown tab's problems, when the status bar's count is clicked (PRD PLAIN-8). */
export interface ProblemListMessage {
  readonly type: 'problemList';
  readonly tabId: TabId;
}

/** Runs a formatting command from the host's toolbar on the shown tab (PRD LIVE-7). */
export interface CommandMessage {
  readonly type: 'command';
  readonly tabId: TabId;
  readonly command: string;
  /** A new table's columns, for the table command, when the toolbar's size picker chose a size. */
  readonly columns?: number;
  /** A new table's rows, the header counted, with `columns`. */
  readonly rows?: number;
}

/** Text to insert at a tab's cursor, such as the link to a pasted image or pasted text written as Markdown. */
export interface InsertTextMessage {
  readonly type: 'insertText';
  readonly tabId: TabId;
  readonly text: string;
  /** Whether the text is Markdown blocks, which go on lines of their own, rather than text for the cursor. */
  readonly blocks: boolean;
  /** Whether the cursor goes to the line below the blocks, so an inserted image shows at once (PRD IMG-11). */
  readonly below?: boolean;
}

/** The user's editor settings, sent when the page is ready and whenever they change. */
export interface PreferencesMessage {
  readonly type: 'preferences';
  readonly lineNumbers: boolean;
  readonly wordWrap: boolean;

  /** Whether Live Preview and Source check spelling: the setting, and false where Windows' checker is missing. */
  readonly spellCheck: boolean;

  /** A CSS font list for Source and plain text, or an empty string for the page's own. */
  readonly fontFamily: string;

  /** The font size for Source and plain text, in CSS pixels. */
  readonly fontSize: number;
}

/** The document's zoom level, sent when the page is ready and whenever the user changes it (PRD PLAIN-4). */
export interface ZoomMessage {
  readonly type: 'zoom';

  /** The level as a percentage: 100 is the normal size. */
  readonly percent: number;
}

/**
 * A document's rendered HTML, to lay out in the print copy before the host prints it or writes it as PDF; the page
 * answers `printReady`. The title becomes the page's, which the PDF and the print dialog use.
 */
export interface PrintMessage {
  readonly type: 'print';
  readonly title: string;
  readonly body: string;
}

/**
 * A plain-text document, to lay out in the print copy in the editor's font (PRD PLAIN-5); the page answers
 * `printReady`, as it does for `print`. The text is shown as text, never parsed as HTML.
 */
export interface PrintTextMessage {
  readonly type: 'printText';
  readonly title: string;
  readonly text: string;
}

/** A document's rendered HTML, to copy as rich text (PRD EXP-5); the page answers `richText`. */
export interface CopyRichTextMessage {
  readonly type: 'copyRichText';
  readonly body: string;
}

/** A message the host sends. */
export type HostMessage =
  | PreferencesMessage
  | ZoomMessage
  | RenderedMessage
  | LinkPreviewMessage
  | SpellingMessage
  | MisspelledWordsMessage
  | CtrlMessage
  | RevealMessage
  | LoadMessage
  | SelectMessage
  | CloseMessage
  | FlushMessage
  | LivePreviewMapMessage
  | ProblemsMessage
  | ProblemListMessage
  | HeadingsMessage
  | EmojiMessage
  | CommandMessage
  | InsertTextMessage
  | PrintMessage
  | PrintTextMessage
  | CopyRichTextMessage;
