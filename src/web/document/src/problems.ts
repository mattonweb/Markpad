// A data file's syntax problems, which the host finds with the parsers that read front matter and the editor
// underlines (PRD PLAIN-7). The newest problems for each tab are kept, so a tab shown again, or handed its text again
// after the page restarted, gets its underlines back while its text is the version they were found in.
import { diagnosticCount, setDiagnostics, type Diagnostic } from '@codemirror/lint';
import type { EditorState, TransactionSpec } from '@codemirror/state';
import type { ProblemsMessage, TabId, TabMode } from './bridge';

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
   * Gets the transaction that underlines a tab's problems: those kept for its text's version, in YAML or TOML mode,
   * and none otherwise, which clears any underlines it had. A YAML or TOML tab always takes the list, even an empty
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
      to: Math.min(Math.max(problem.to, problem.from), length),
      severity: 'error',
      message: problem.message,
    }));
    return data || diagnosticCount(state) > 0 ? setDiagnostics(state, diagnostics) : {};
  }
}
