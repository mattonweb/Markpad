// Reports the page's own script errors to the host, which writes them in Markpad's log (PRD QUAL-4, docs/SDD.md
// sections 12.20 and 12.45): those nothing caught, and those the page caught and recovered from. A report holds the
// error's kind and where it was thrown, never its message: a message can quote a value, and the log never holds
// document text.
import type { CaughtWhile, PageErrorMessage } from './bridge';

/**
 * The most errors nothing caught that one page load reports, so an error thrown on every frame cannot flood the host.
 * Caught errors have a limit of the same size of their own, so a diagram that fails while it is typed cannot use up
 * the reports of worse errors.
 */
export const mostReports = 20;

/** The most stack frames one report carries: where it was thrown, and the calls that led there. */
export const mostFrames = 8;

/** The most characters of an error's kind or of one frame. */
const mostCharacters = 300;

/** The end of a stack frame: a line and column, a place in the browser's own code, or a promise's index. */
const frameEnd = /(?::\d+:\d+|<anonymous>|index \d+)\)?$/;

/** Reports a caught error to the host, once {@link reportErrors} has run. */
let reportCaught: (doing: CaughtWhile, error: unknown) => void = () => undefined;

/**
 * Takes an error the page caught and recovered from: writes it to the console and reports it for the host's log.
 * @param doing What the page was doing, which the log names.
 * @param error What was thrown.
 */
export function caught(doing: CaughtWhile, error: unknown): void {
  console.error(error);
  reportCaught(doing, error);
}

/**
 * Makes the report of one error: its kind, such as `TypeError`, and its stack's frames, each `at` a function and an
 * address in the page's scripts. A thrown value that is not an error is reported by its type only.
 */
export function errorReport(error: unknown, where?: string): PageErrorMessage {
  if (!(error instanceof Error)) {
    return { type: 'pageError', name: `a thrown ${typeof error}`, frames: where === undefined ? [] : [where] };
  }

  const frames = framesOf(error);
  return {
    type: 'pageError',
    name: error.name.slice(0, mostCharacters),
    frames: frames.length === 0 && where !== undefined ? [where] : frames,
  };
}

/**
 * Reads an error's frames from its stack. The stack starts with the message, which can quote lines of the document,
 * as Mermaid's do, and such a line can itself start with "at". So the message is cut off first, and only the unbroken
 * run of frames that ends the stack counts, in case the message was changed after the stack was written.
 * @param error The error.
 * @returns Its first frames, innermost first.
 */
function framesOf(error: Error): string[] {
  const stack = error.stack ?? '';
  const message = stack.indexOf(error.message);
  const lines = (message < 0 ? stack : stack.slice(message + error.message.length))
    .trimEnd()
    .split('\n')
    .map((line) => line.trim());
  return lines
    .slice(lines.findLastIndex((line) => !line.startsWith('at ')) + 1)
    .filter((line) => frameEnd.test(line))
    .slice(0, mostFrames)
    .map((line) => line.slice(0, mostCharacters));
}

/**
 * Reports each error the page's scripts threw and nothing caught, and each promise rejected with nothing to catch
 * it, up to {@link mostReports} for the page's life. From then on, each error given to {@link caught} is reported too,
 * up to as many again, and the same one only once: a broken diagram fails again at every keystroke and redraw.
 */
export function reportErrors(target: EventTarget, send: (report: PageErrorMessage) => void): void {
  const caughtBefore = new Set<string>();
  reportCaught = (doing, error) => {
    const message: PageErrorMessage = { ...errorReport(error), doing };
    const key = JSON.stringify(message);
    if (caughtBefore.size < mostReports && !caughtBefore.has(key)) {
      caughtBefore.add(key);
      send(message);
    }
  };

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
