// A data file's syntax problems, which the host finds with the parsers that read front matter and the editor
// underlines (PRD PLAIN-7). The newest problems for each tab are kept, so a tab shown again, or handed its text again
// after the page restarted, gets its underlines back while its text is the version they were found in. F8 and
// Shift+F8 move between them, and a list under the editor, CodeMirror's own lint panel, shows them all (PRD PLAIN-8).
import {
  closeLintPanel,
  diagnosticCount,
  nextDiagnostic,
  openLintPanel,
  previousDiagnostic,
  setDiagnostics,
  type Diagnostic,
} from '@codemirror/lint';
import { EditorState, type Extension, type TransactionSpec } from '@codemirror/state';
import { type Command, type EditorView, keymap, runScopeHandlers, ViewPlugin } from '@codemirror/view';
import type { ProblemsMessage, TabId, TabMode } from './bridge';

/** The keymap scope of the keys that work while the list has the keyboard, where the editor's own keys do not. */
const listScope = 'problem-list';

/**
 * Opens the list of problems and moves the keyboard into it, or closes it and gives the keyboard back to the editor.
 * @param view The editor.
 * @returns Always `true`, so the key goes no further.
 */
export function toggleProblemList(view: EditorView): boolean {
  if (closeLintPanel(view)) {
    view.focus();
    return true;
  }

  return openLintPanel(view);
}

/**
 * Makes a command that selects another problem and gives the editor the keyboard, which the list may have.
 * @param move CodeMirror's command to the next or the previous problem.
 * @returns The command.
 */
function moveTo(move: Command): Command {
  return (view) => {
    const moved = move(view);
    view.focus();
    return moved;
  };
}

/**
 * Listens to the list for what CodeMirror's panel leaves out: the problem keys, and giving the keyboard back to the
 * editor when its close button is clicked.
 */
const listEvents = ViewPlugin.define((view) => {
  const inList = (event: Event) => event.target instanceof Element && event.target.closest('.cm-panel-lint') !== null;
  const onKey = (event: KeyboardEvent) => {
    if (inList(event) && runScopeHandlers(view, event, listScope)) {
      event.preventDefault();
    }
  };
  const onClick = (event: MouseEvent) => {
    if (inList(event) && (event.target as Element).closest('button[name=close]') !== null) {
      view.focus();
    }
  };
  view.dom.addEventListener('keydown', onKey);
  view.dom.addEventListener('click', onClick);
  return {
    destroy: () => {
      view.dom.removeEventListener('keydown', onKey);
      view.dom.removeEventListener('click', onClick);
    },
  };
});

/**
 * Gets the keys for a data file's problems, F8 to the next, Shift+F8 to the previous and Ctrl+Shift+M for the list,
 * with the list's words.
 * @returns The extension.
 */
export function problemTools(): Extension {
  const scope = `editor ${listScope}`;
  return [
    keymap.of([
      { key: 'F8', run: moveTo(nextDiagnostic), shift: moveTo(previousDiagnostic), scope },
      { key: 'Mod-Shift-m', run: toggleProblemList, scope },
    ]),
    listEvents,
    EditorState.phrases.of({ Diagnostics: 'Problems', 'No diagnostics': 'No problems' }),
  ];
}

/** Keeps each tab's newest problems and turns them into the editor's underlines. */
export class TabProblems {
  private readonly latest = new Map<TabId, ProblemsMessage>();

  /**
   * Keeps a tab's newest problems.
   * @param message The problems.
   */
  keep(message: ProblemsMessage): void {
    this.latest.set(message.tabId, message);
  }

  /**
   * Forgets a closed tab's problems.
   * @param tabId The tab.
   */
  forget(tabId: TabId): void {
    this.latest.delete(tabId);
  }

  /**
   * Gets the transaction that underlines a tab's problems, each with its line for the list: those kept for
   * its text's version, in YAML or TOML mode, and none otherwise, which clears any underlines it had. A YAML or TOML tab always takes the list, even an empty
   * one onto no underlines: an edit that deletes an underlined range drops the underline but not its gutter marker,
   * which only a new list clears. Any other tab with no underlines is left alone, so it never takes the lint state on.
   * @param state The tab's state.
   * @param tabId The tab.
   * @param version The version of its text.
   * @param mode Its mode.
   * @returns The transaction.
   */
  underline(state: EditorState, tabId: TabId, version: number, mode: TabMode): TransactionSpec {
    const message = this.latest.get(tabId);
    const data = mode === 'yaml' || mode === 'toml';
    const shown = data && message?.version === version ? message.problems : [];
    const length = state.doc.length;
    const diagnostics: Diagnostic[] = shown.map((problem) => ({
      from: Math.min(problem.from, length),
      source: `Ln ${state.doc.lineAt(Math.min(problem.from, length)).number}`,
      to: Math.min(Math.max(problem.to, problem.from), length),
      severity: 'error',
      message: problem.message,
    }));
    return data || diagnosticCount(state) > 0 ? setDiagnostics(state, diagnostics) : {};
  }
}
