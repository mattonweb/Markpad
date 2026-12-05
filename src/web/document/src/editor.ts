// The editor: one CodeMirror view, and one editor state per tab, so switching tabs keeps each tab's cursor, selection
// and undo history (docs/SDD.md section 4.3). Edits go to the host in batches at most every 50 ms; each names the
// version it was made against, and the host holds the authoritative text (section 5.3).
import { Compartment, EditorState, type ChangeSet, type Extension } from '@codemirror/state';
import {
  drawSelection,
  EditorView,
  highlightActiveLine,
  keymap,
  lineNumbers,
  type ViewUpdate,
} from '@codemirror/view';
import { defaultKeymap, history, historyKeymap, indentWithTab } from '@codemirror/commands';
import { markdown } from '@codemirror/lang-markdown';
import { defaultHighlightStyle, syntaxHighlighting } from '@codemirror/language';
import { gotoLine, highlightSelectionMatches, search, searchKeymap } from '@codemirror/search';
import type { LoadMessage, TabId, TabMode, WireChange } from './bridge';
import { toWireChanges } from './changes';

/** The modes the editor shows; Read mode hides it. */
export type EditorMode = Exclude<TabMode, 'read'>;

/** How long edits wait before they go to the host, so fast typing sends one batch rather than many. */
const batchMilliseconds = 50;

/** How long the cursor and scroll position must stay still before they go to the host. */
const viewStateMilliseconds = 1000;

/** What the editor tells the host. */
export interface EditorHost {
  /** Sends one batch of edits, made against `baseVersion`. */
  sendChanges(tabId: TabId, baseVersion: number, version: number, changes: WireChange[]): void;

  /** Sends where the cursor is and the first line in view. */
  sendViewState(tabId: TabId, cursor: number, scrollTop: number): void;
}

/** One tab's editor state, and what the host has not heard about yet. */
interface EditorTab {
  state: EditorState;
  mode: EditorMode;
  version: number;
  pending: ChangeSet | undefined;
  scrollTo: number | undefined;
}

/** Markdown coloring for Source mode, none for plain text (PRD PLAIN-1). */
const language = new Compartment();

/**
 * Gets the language extensions for a mode.
 * @param mode The mode.
 * @returns Markdown with its coloring, or nothing.
 */
function languageFor(mode: EditorMode): Extension {
  return mode === 'source' ? [markdown(), syntaxHighlighting(defaultHighlightStyle)] : [];
}

/** Holds every tab's editor state and shows the selected one. */
export class EditorTabs {
  private readonly tabs = new Map<TabId, EditorTab>();
  private readonly view: EditorView;
  private readonly host: EditorHost;
  private current: TabId | undefined;
  private batchTimer: number | undefined;
  private viewTimer: number | undefined;

  /**
   * Creates the editor.
   * @param parent The element the editor fills.
   * @param host Where edits and view states go.
   */
  constructor(parent: HTMLElement, host: EditorHost) {
    this.host = host;
    this.view = new EditorView({ parent });
  }

  /**
   * Tells whether the page holds a tab.
   * @param tabId The tab.
   * @returns Whether it does.
   */
  has(tabId: TabId): boolean {
    return this.tabs.has(tabId);
  }

  /**
   * Takes a tab's whole text: a tab the page does not hold yet, or one whose text the host replaced. Edits not yet
   * sent are dropped, since the host's text is the one that counts.
   * @param message The tab's text and where its cursor and view were.
   */
  load(message: LoadMessage): void {
    const mode: EditorMode = message.mode === 'plainText' ? 'plainText' : 'source';
    const cursor = Math.min(message.cursor, message.text.length);
    const state = EditorState.create({
      doc: message.text,
      selection: { anchor: cursor },
      extensions: this.extensionsFor(mode),
    });
    this.tabs.set(message.tabId, { state, mode, version: message.version, pending: undefined, scrollTo: message.scrollTop });
    if (this.current === message.tabId) {
      this.current = undefined;
      this.select(message.tabId, mode);
    }
  }

  /**
   * Shows a tab in a mode, after sending the shown tab's last edits.
   * @param tabId The tab, which the page holds.
   * @param mode Source or plain text.
   */
  select(tabId: TabId, mode: EditorMode): void {
    const next = this.tabs.get(tabId);
    if (next === undefined) {
      return;
    }

    if (this.current !== tabId) {
      this.leaveCurrent();
      this.current = tabId;
      this.view.setState(next.state);
    }

    if (next.mode !== mode) {
      next.mode = mode;
      this.view.dispatch({ effects: language.reconfigure(languageFor(mode)) });
    }

    this.restoreScroll(next);
    this.view.focus();
  }

  /** Sends the shown tab's last edits and stops showing it, for when the tab goes to Read mode. */
  hide(): void {
    this.leaveCurrent();
    this.current = undefined;
  }

  /**
   * Forgets a closed tab.
   * @param tabId The tab.
   */
  close(tabId: TabId): void {
    if (this.current === tabId) {
      this.current = undefined;
      this.view.setState(EditorState.create({ doc: '' }));
    }

    this.tabs.delete(tabId);
  }

  /**
   * Sends a tab's edits now, before a save.
   * @param tabId The tab.
   * @returns The tab's version once they are sent, or `undefined` for a tab the page does not hold.
   */
  flush(tabId: TabId): number | undefined {
    const tab = this.tabs.get(tabId);
    if (tab === undefined) {
      return undefined;
    }

    this.sendPending(tabId, tab);
    return tab.version;
  }

  /**
   * Moves the cursor to a source offset and scrolls it to the top, as an outline heading asks.
   * @param position The offset.
   */
  reveal(position: number): void {
    const anchor = Math.min(position, this.view.state.doc.length);
    this.view.dispatch({ selection: { anchor }, effects: EditorView.scrollIntoView(anchor, { y: 'start' }) });
    this.view.focus();
  }

  /**
   * Gets the extensions every tab's state has, with the mode's language.
   * @param mode The mode.
   * @returns The extensions.
   */
  private extensionsFor(mode: EditorMode): Extension[] {
    return [
      lineNumbers(),
      history(),
      drawSelection(),
      highlightActiveLine(),
      highlightSelectionMatches(),
      search({ top: true }),
      EditorView.lineWrapping,
      keymap.of([{ key: 'Mod-g', run: gotoLine }, ...searchKeymap, ...defaultKeymap, ...historyKeymap, indentWithTab]),
      language.of(languageFor(mode)),
      EditorView.updateListener.of((update) => this.onUpdate(update)),
    ];
  }

  /**
   * Collects a tab's edits and notes view changes, after every update of the shown tab.
   * @param update The update.
   */
  private onUpdate(update: ViewUpdate): void {
    const tab = this.current === undefined ? undefined : this.tabs.get(this.current);
    if (tab === undefined) {
      return;
    }

    if (update.docChanged) {
      tab.pending = tab.pending === undefined ? update.changes : tab.pending.compose(update.changes);
      this.batchTimer ??= window.setTimeout(() => this.sendCurrent(), batchMilliseconds);
    }

    if (update.docChanged || update.selectionSet || update.viewportChanged) {
      window.clearTimeout(this.viewTimer);
      this.viewTimer = window.setTimeout(() => this.sendViewState(), viewStateMilliseconds);
    }
  }

  /** Sends the shown tab's waiting edits, when the batch timer fires. */
  private sendCurrent(): void {
    this.batchTimer = undefined;
    const tab = this.current === undefined ? undefined : this.tabs.get(this.current);
    if (this.current !== undefined && tab !== undefined) {
      this.sendPending(this.current, tab);
    }
  }

  /**
   * Sends a tab's waiting edits as one batch.
   * @param tabId The tab.
   * @param tab Its state.
   */
  private sendPending(tabId: TabId, tab: EditorTab): void {
    if (tab.pending === undefined) {
      return;
    }

    const changes = toWireChanges(tab.pending);
    tab.pending = undefined;
    tab.version += 1;
    this.host.sendChanges(tabId, tab.version - 1, tab.version, changes);
  }

  /** Sends where the shown tab's cursor is and its first line in view. */
  private sendViewState(): void {
    if (this.current !== undefined) {
      this.host.sendViewState(this.current, this.view.state.selection.main.head, this.firstLineInView());
    }
  }

  /** Keeps the shown tab's state, scroll position and edits before another tab takes the view. */
  private leaveCurrent(): void {
    const tab = this.current === undefined ? undefined : this.tabs.get(this.current);
    if (this.current === undefined || tab === undefined) {
      return;
    }

    window.clearTimeout(this.batchTimer);
    this.batchTimer = undefined;
    tab.state = this.view.state;
    tab.scrollTo = this.firstLineInView();
    this.sendPending(this.current, tab);
  }

  /**
   * Scrolls a tab back to where it was, once, after it takes the view.
   * @param tab The tab.
   */
  private restoreScroll(tab: EditorTab): void {
    if (tab.scrollTo === undefined) {
      return;
    }

    const position = Math.min(tab.scrollTo, this.view.state.doc.length);
    tab.scrollTo = undefined;
    this.view.dispatch({ effects: EditorView.scrollIntoView(position, { y: 'start' }) });
  }

  /**
   * Gets the offset of the first line in view.
   * @returns The offset.
   */
  private firstLineInView(): number {
    return this.view.lineBlockAtHeight(this.view.scrollDOM.scrollTop).from;
  }
}
