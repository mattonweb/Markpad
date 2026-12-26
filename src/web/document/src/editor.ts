// The editor: one CodeMirror view, and one editor state per tab, so switching tabs keeps each tab's cursor, selection
// and undo history (docs/SDD.md section 4.3). Edits go to the host in batches at most every 50 ms; each names the
// version it was made against, and the host holds the authoritative text (section 5.3). In Live Preview the host
// sends a map after each pause in typing, which the editor maps forward through the edits made since (section 4.4).
import { Compartment, EditorState, type Extension } from '@codemirror/state';
import { drawSelection, EditorView, highlightActiveLine, keymap, type ViewUpdate } from '@codemirror/view';
import { defaultKeymap, history, historyKeymap, indentWithTab } from '@codemirror/commands';
import { closeLintPanel } from '@codemirror/lint';
import { gotoLine, highlightSelectionMatches, search, searchKeymap } from '@codemirror/search';
import type { EditHistory, LivePreviewMapMessage, LoadMessage, ProblemsMessage, TabId } from './bridge';
import { toWireChanges } from './changes';
import { formatBindings, runFormat } from './bindings';
import type { EditorHost } from './editorHost';
import { cursorLine, editKept, type EditorTab, noteChanges, openTab } from './editorTab';
import { caught } from './errors';
import { activeFormats, headingLevelAt, type FormatCommand, type TableSize } from './formatting';
import { markdownCompletion } from './completions';
import { saveHistory } from './moves';
import { imageInput } from './images';
import { lineInput } from './lineInput';
import { linkBox } from './links';
import { insertBlocks, pasteInput } from './paste';
import { defaultPreferences, preferenceEffects, preferenceExtensions, type EditorPreferences } from './preferences';
import { previewEffect } from './preview';
import { TabProblems, toggleProblemList } from './problems';
import { statusReports, textStatus } from './status';
import { type EditorMode, editorModeOf, isMarkdownMode, modeLanguage } from './syntax';
import { taskAt, taskEdit } from './tasks';
import { followColorScheme } from './theme';

/** How long edits wait before they go to the host, so fast typing sends one batch rather than many. */
const batchMilliseconds = 50;

/** How long the cursor and scroll position must stay still before they go to the host. */
const viewStateMilliseconds = 1000;

/** How long scrolling must settle before the editor reports what is in view. */
const settleMilliseconds = 120;

/** Markdown coloring for Source mode, Live Preview's decorations, a data file's coloring, or nothing for plain text. */
const language = new Compartment();

/** Holds every tab's editor state and shows the selected one. */
export class EditorTabs {
  private readonly tabs = new Map<TabId, EditorTab>();
  private readonly view: EditorView;
  private readonly host: EditorHost;
  private current: TabId | undefined;
  private batchTimer: number | undefined;
  private viewTimer: number | undefined;
  private settleTimer: number | undefined;
  private reportedBlock: string | undefined;
  private readonly markdownTools = [
    formatBindings(() => this.forShown((tabId) => this.host.sendPickImage(tabId)), () => this.host),
    imageInput(
      (image) => this.forShown((tabId) => this.host.sendImage(tabId, image)),
      (files) => this.current !== undefined && this.host.sendFiles(this.current, files),
    ),
    pasteInput((html, text) => this.forShown((tabId) => this.host.sendPaste(tabId, html, text))),
    linkBox((href) => this.host.followLink(href)),
    markdownCompletion(() => this.host, () => this.current),
  ];
  private preferences = defaultPreferences;
  private readonly problems = new TabProblems();

  /**
   * Creates the editor.
   * @param parent The element the editor fills.
   * @param host Where edits and view states go.
   */
  constructor(parent: HTMLElement, host: EditorHost) {
    this.host = host;
    this.view = new EditorView({ parent });
    this.view.scrollDOM.addEventListener('scroll', () => this.scheduleVisibleRange(), { passive: true });
    followColorScheme((dark) => this.prefer({ dark }));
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
   * sent are dropped, since the host's text is the one that counts. A tab moved from another window brings its undo
   * history.
   * @param message The tab's text, where its cursor and view were, and any undo history.
   */
  load(message: LoadMessage): void {
    const mode = editorModeOf(message.mode);
    this.tabs.set(message.tabId, openTab(message, mode, this.extensionsFor(mode)));
    if (this.current === message.tabId) {
      this.current = undefined;
      this.select(message.tabId, mode);
    }
  }

  /**
   * Shows a tab in a mode, after sending the shown tab's last edits.
   * @param tabId The tab, which the page holds.
   * @param mode Live Preview, Source, plain text, YAML or TOML.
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
      this.reportedBlock = undefined;
    }

    if (next.mode !== mode) {
      next.mode = mode;
      next.mapped = -1;
      closeLintPanel(this.view);
      const reconfigured = language.reconfigure(modeLanguage(mode, this.markdownTools, this.host));
      this.view.dispatch({ effects: [reconfigured, ...preferenceEffects(this.preferences, mode)] });
    }

    this.view.dispatch(this.problems.underline(this.view.state, tabId, next.version, mode));
    this.restoreScroll(next);
    this.view.focus();
    this.scheduleVisibleRange();
    this.reportBlock();
  }

  /**
   * Runs a formatting command the host's toolbar sent on the shown tab, in Live Preview or Source mode.
   * @param tabId The tab.
   * @param command The command.
   * @param size A new table's size, for the table command, when the toolbar's size picker chose one.
   */
  format(tabId: TabId, command: FormatCommand, size?: TableSize): void {
    const tab = this.tabs.get(tabId);
    if (this.current === tabId && tab !== undefined && isMarkdownMode(tab.mode)) {
      runFormat(this.view, command, size);
      // The host shows a style as soon as it is chosen, so it is told what the line is even when nothing changed.
      this.reportedBlock = undefined;
      this.reportBlock();
    }
  }

  /**
   * Inserts text at a tab's cursor in Live Preview or Source mode, as the host's answer to a paste. A tab not shown
   * takes it in its kept state and sends it at once.
   * @param tabId The tab.
   * @param text The text.
   * @param blocks Whether the text is Markdown blocks, which go on lines of their own.
   * @param below Whether the cursor goes to the line below the blocks, so an image shows at once.
   */
  insert(tabId: TabId, text: string, blocks: boolean, below = false): void {
    const tab = this.tabs.get(tabId);
    if (tab === undefined || !isMarkdownMode(tab.mode)) {
      return;
    }

    const insertion = (state: EditorState) =>
      blocks ? insertBlocks(state, text, below) : state.replaceSelection(text);
    if (this.current === tabId) {
      this.view.dispatch(insertion(this.view.state), { userEvent: 'input.paste', scrollIntoView: true });
      return;
    }

    editKept(tab, insertion(tab.state), { userEvent: 'input.paste' });
    this.sendPending(tabId, tab);
  }

  /**
   * Ticks or unticks a task of a tab Read mode shows, in the tab's kept state, so it is an edit like any other once
   * the tab is edited again, and sends it at once (PRD NAV-9).
   * @param tabId The tab.
   * @param position Where the task's `[` is.
   * @param done Whether the task is to be done.
   * @returns Whether the task now is as asked: false when the text has no task's box there.
   */
  setTask(tabId: TabId, position: number, done: boolean): boolean {
    const tab = this.current === tabId ? undefined : this.tabs.get(tabId);
    const was = tab === undefined ? undefined : taskAt(tab.state, position);
    if (tab === undefined || was === undefined) {
      return false;
    }

    if (was !== done) {
      editKept(tab, taskEdit(position, done));
      this.sendPending(tabId, tab);
      this.reportStatus(tabId);
    }

    return true;
  }

  /**
   * Underlines a YAML or TOML tab's syntax problems, when they were found in the text the shown tab has; otherwise
   * they are kept for when the tab is shown again, and the host checks the newer text after its pause.
   * @param message The problems.
   */
  showProblems(message: ProblemsMessage): void {
    this.problems.keep(message);
    const tab = this.tabs.get(message.tabId);
    if (tab !== undefined && this.current === message.tabId && tab.pending === undefined) {
      this.view.dispatch(this.problems.underline(this.view.state, message.tabId, tab.version, tab.mode));
    }
  }

  /**
   * Opens or closes the list of the shown YAML or TOML tab's problems, when the status bar's count is clicked.
   * @param tabId The tab.
   */
  toggleProblems(tabId: TabId): void {
    const mode = this.tabs.get(tabId)?.mode;
    if (this.current === tabId && (mode === 'yaml' || mode === 'toml')) {
      toggleProblemList(this.view);
    }
  }

  /**
   * Draws a Live Preview map over the shown tab, mapped forward through the edits made since its version. A map for
   * a tab not shown in Live Preview, or older than the batches the tab keeps, is dropped: the host sends another.
   * @param message The map.
   */
  showMap(message: LivePreviewMapMessage): void {
    const tab = this.tabs.get(message.tabId);
    if (tab === undefined || this.current !== message.tabId || tab.mode !== 'livePreview') {
      return;
    }

    const state = this.view.state;
    const changes = tab.history.since(message.version, tab.version, tab.pending, state.doc.length);
    if (changes === undefined) {
      return;
    }

    const effect = previewEffect(state, message.entries, changes.empty ? undefined : changes, this.host);
    this.view.dispatch({ effects: effect });
    tab.history.forget(message.version);
    tab.mapped = Math.max(tab.mapped, message.version);
  }

  /** Sends the shown tab's last edits and stops showing it, for when the tab goes to Read mode. */
  hide(): void {
    this.leaveCurrent();
    this.current = undefined;
  }

  /**
   * Sends a tab's status once, for a tab Read mode shows, whose hidden editor reports nothing itself.
   * @param tabId The tab.
   */
  reportStatus(tabId: TabId): void {
    const tab = this.tabs.get(tabId);
    if (tab !== undefined) {
      this.host.sendStatus(tabId, textStatus(tab.state));
    }
  }

  /**
   * Applies the user's editor settings to every tab: the shown one at once, the others in their kept states.
   * @param changed The settings that changed; the others stay.
   */
  prefer(changed: Partial<EditorPreferences>): void {
    this.preferences = { ...this.preferences, ...changed };
    for (const [tabId, tab] of this.tabs) {
      const effects = preferenceEffects(this.preferences, tab.mode);
      if (this.current === tabId) {
        this.view.dispatch({ effects });
      } else {
        tab.state = tab.state.update({ effects }).state;
      }
    }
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
    this.problems.forget(tabId);
  }

  /**
   * Sends a tab's edits now, before a save or a move to another window.
   * @param tabId The tab.
   * @param withHistory Whether to give the tab's undo history too, for a move.
   * @returns The tab's version once they are sent, -1 for a tab the page does not hold, and any history.
   */
  flush(tabId: TabId, withHistory: boolean): { version: number; history?: EditHistory } {
    const tab = this.tabs.get(tabId);
    if (tab === undefined) {
      return { version: -1 };
    }

    this.sendPending(tabId, tab);
    const state = tabId === this.current ? this.view.state : tab.state;
    return withHistory ? { version: tab.version, history: saveHistory(state) } : { version: tab.version };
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
      ...preferenceExtensions(this.preferences, mode),
      history(),
      lineInput(),
      drawSelection(),
      highlightActiveLine(),
      highlightSelectionMatches(),
      search({ top: true }),
      keymap.of([{ key: 'Mod-g', run: gotoLine }, ...searchKeymap, ...defaultKeymap, ...historyKeymap, indentWithTab]),
      language.of(modeLanguage(mode, this.markdownTools, this.host)),
      statusReports((status) => this.forShown((tabId) => this.host.sendStatus(tabId, status))),
      EditorView.updateListener.of((update) => this.onUpdate(update)),
      EditorView.exceptionSink.of((error) => caught('running the editor', error)),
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
      noteChanges(tab, update.changes);
      this.batchTimer ??= window.setTimeout(() => this.sendCurrent(), batchMilliseconds);
      this.scheduleVisibleRange();
    }

    if (tab.mode === 'livePreview' && cursorLine(update.startState) !== cursorLine(update.state)) {
      this.flushForMap(tab);
    }

    if (update.docChanged || update.selectionSet) {
      this.reportBlock();
    }

    if (update.docChanged || update.selectionSet || update.viewportChanged) {
      window.clearTimeout(this.viewTimer);
      this.viewTimer = window.setTimeout(() => this.sendViewState(), viewStateMilliseconds);
    }
  }

  /**
   * Sends the shown tab's waiting edits at once and asks the host to map them now, when the cursor leaves a line
   * whose changes the newest map does not hold, so the line renders without waiting for the pause (section 4.4).
   * @param tab The shown tab.
   */
  private flushForMap(tab: EditorTab): void {
    if (this.current === undefined || (tab.pending === undefined && tab.mapped >= tab.version)) {
      return;
    }

    window.clearTimeout(this.batchTimer);
    this.batchTimer = undefined;
    this.sendPending(this.current, tab);
    this.host.sendMapNow(this.current);
  }

  /**
   * Sends something the user pasted, dropped or asked for to the host, for the shown tab.
   * @param send Sends it, given the tab.
   */
  private forShown(send: (tabId: TabId) => void): void {
    if (this.current !== undefined) {
      send(this.current);
    }
  }

  /** Tells the host the shown tab's cursor line heading level and formats, when they differ from the last it heard. */
  private reportBlock(): void {
    const level = headingLevelAt(this.view.state);
    const formats = activeFormats(this.view.state);
    const report = [level, ...formats].join(' ');
    if (this.current !== undefined && report !== this.reportedBlock) {
      this.reportedBlock = report;
      this.host.sendBlock(this.current, level, formats);
    }
  }

  /** Reports what is in view once scrolling or typing settles: an edit changes the text in view as a scroll does. */
  private scheduleVisibleRange(): void {
    window.clearTimeout(this.settleTimer);
    this.settleTimer = window.setTimeout(() => this.sendVisibleRange(), settleMilliseconds);
  }

  /** Sends the first and last offsets in the shown tab's view. */
  private sendVisibleRange(): void {
    if (this.current === undefined) {
      return;
    }

    const top = this.view.scrollDOM.scrollTop;
    const from = this.view.lineBlockAtHeight(top).from;
    const to = this.view.lineBlockAtHeight(top + this.view.scrollDOM.clientHeight).to;
    this.host.sendVisibleRange(this.current, from, to);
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
    tab.history.record(tab.version + 1, tab.pending);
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
