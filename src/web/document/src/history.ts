// The batches a tab sent the host, kept until a Live Preview map catches up with them. The host maps a version of the
// text; by the time the map arrives the editor may hold newer text, so the page maps the entries forward through what
// changed since (docs/SDD.md section 4.4). A plain class over CodeMirror's change sets, so it tests without a browser.
import { ChangeSet } from '@codemirror/state';

/** How many batches a tab keeps. A map older than that is dropped, and the next one is drawn instead. */
const batchLimit = 500;

/** One batch: the changes that took the text from `version - 1` to `version`. */
interface Batch {
  readonly version: number;
  readonly changes: ChangeSet;
}

/** The batches a tab sent since its newest map. */
export class ChangeHistory {
  private batches: Batch[] = [];

  /**
   * Keeps a batch as it goes to the host.
   * @param version The version the batch makes.
   * @param changes The batch's changes, against the text before it.
   */
  record(version: number, changes: ChangeSet): void {
    this.batches.push({ version, changes });
    if (this.batches.length > batchLimit) {
      this.batches.shift();
    }
  }

  /**
   * Gets what changed between a version and the editor's text.
   * @param version The version a map was made from.
   * @param current The version of the newest batch sent.
   * @param unsent The changes not yet sent, if any.
   * @param length The editor text's length, for when nothing changed.
   * @returns The changes, or `undefined` when the batches since that version are no longer kept.
   */
  since(version: number, current: number, unsent: ChangeSet | undefined, length: number): ChangeSet | undefined {
    const after = this.batches.filter((batch) => batch.version > version);
    if (version > current || after.length !== current - version) {
      return undefined;
    }

    const sent = after.reduce<ChangeSet | undefined>(
      (composed, batch) => (composed === undefined ? batch.changes : composed.compose(batch.changes)),
      undefined,
    );
    const all = sent === undefined ? unsent : unsent === undefined ? sent : sent.compose(unsent);
    return all ?? ChangeSet.empty(length);
  }

  /**
   * Forgets the batches a map has caught up with.
   * @param version The version the map was made from.
   */
  forget(version: number): void {
    this.batches = this.batches.filter((batch) => batch.version > version);
  }
}
