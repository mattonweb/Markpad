// Reports the page's own script errors to the host, which writes them in Markpad's log (PRD QUAL-4, docs/SDD.md
// section 12.20). A report holds the error's kind and where it was thrown, never its message: a message can quote a
// value, and the log never holds document text.
import type { PageErrorMessage } from './bridge';

/** The most errors one page load reports, so an error thrown on every frame cannot flood the host. */
export const mostReports = 20;

/** The most stack frames one report carries: where it was thrown, and the calls that led there. */
export const mostFrames = 8;

/** The most characters of an error's kind or of one frame. */
const mostCharacters = 300;

/**
 * Makes the report of one error: its kind, such as `TypeError`, and its stack's frames, each `at` a function and an
 * address in the page's scripts. A thrown value that is not an error is reported by its type only.
 */
export function errorReport(error: unknown, where?: string): PageErrorMessage {
  if (!(error instanceof Error)) {
    return { type: 'pageError', name: `a thrown ${typeof error}`, frames: where === undefined ? [] : [where] };
  }

  const frames = (error.stack ?? '')
    .split('\n')
    .map((line) => line.trim())
    .filter((line) => line.startsWith('at '))
    .slice(0, mostFrames)
    .map((line) => line.slice(0, mostCharacters));
  return {
    type: 'pageError',
    name: error.name.slice(0, mostCharacters),
    frames: frames.length === 0 && where !== undefined ? [where] : frames,
  };
}

/**
 * Reports each error the page's scripts threw and nothing caught, and each promise rejected with nothing to catch
 * it, up to {@link mostReports} for the page's life.
 */
export function reportErrors(target: EventTarget, send: (report: PageErrorMessage) => void): void {
  let reported = 0;
  const report = (message: PageErrorMessage): void => {
    if (reported < mostReports) {
      reported += 1;
      send(message);
    }
  };

  target.addEventListener('error', (event) => {
    const thrown = event as ErrorEvent;
    report(errorReport(thrown.error, `at ${thrown.filename}:${thrown.lineno}:${thrown.colno}`));
  });
  target.addEventListener('unhandledrejection', (event) => {
    report(errorReport((event as PromiseRejectionEvent).reason));
  });
}
