import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PageErrorMessage } from './bridge';
import { caught, errorReport, mostFrames, mostReports, reportErrors } from './errors';

/** An error with a stack as V8 writes one, whose message quotes an invented note. */
function thrownError(frames: number): TypeError {
  const error = new TypeError("Cannot read 'Sow beans in May'");
  error.stack = [
    "TypeError: Cannot read 'Sow beans in May'",
    ...Array.from({ length: frames }, (_, i) => `    at step${i} (https://app.markpad/assets/document.js:1:${i})`),
  ].join('\n');
  return error;
}

describe('errorReport', () => {
  it('reports the kind and the frames, not the message', () => {
    const report = errorReport(thrownError(2));

    expect(report).toEqual({
      type: 'pageError',
      name: 'TypeError',
      frames: [
        'at step0 (https://app.markpad/assets/document.js:1:0)',
        'at step1 (https://app.markpad/assets/document.js:1:1)',
      ],
    });
    expect(JSON.stringify(report)).not.toContain('Sow beans');
  });

  it('keeps at most the first frames', () => {
    expect(errorReport(thrownError(20)).frames).toHaveLength(mostFrames);
  });

  it('leaves out lines of the message that look like frames', () => {
    const quoted = 'Parse error on line 2:\nat Willow Farm (12:30:00)\nat noon --> beans:1:2';
    const error = new Error(quoted);
    const frame = 'at draw (https://app.markpad/render/render.js:1:7)';
    error.stack = `Error: ${quoted}\n    ${frame}`;
    expect(errorReport(error).frames).toEqual([frame]);

    error.message = 'changed after the stack was written';
    error.stack = `Error: at Willow Farm:1:2\nExpecting an arrow\n    ${frame}`;
    expect(errorReport(error).frames).toEqual([frame]);
  });

  it('reports a thrown value that is not an error by its type only', () => {
    expect(errorReport('Sow beans in May')).toEqual({ type: 'pageError', name: 'a thrown string', frames: [] });
  });

  it('falls back to where the event says it was thrown', () => {
    expect(errorReport(null, 'at https://app.markpad/assets/document.js:1:5').frames).toEqual([
      'at https://app.markpad/assets/document.js:1:5',
    ]);
  });
});

describe('reportErrors', () => {
  it('reports errors and unhandled rejections, up to the limit', () => {
    const target = new EventTarget();
    const sent: PageErrorMessage[] = [];
    reportErrors(target, (report) => sent.push(report));

    const error = { error: thrownError(1), filename: '', lineno: 0, colno: 0 };
    target.dispatchEvent(Object.assign(new Event('error'), error));
    target.dispatchEvent(Object.assign(new Event('unhandledrejection'), { reason: new RangeError('too far') }));
    for (let i = 0; i < mostReports; i += 1) {
      target.dispatchEvent(Object.assign(new Event('unhandledrejection'), { reason: 1 }));
    }

    expect(sent).toHaveLength(mostReports);
    expect(sent.slice(0, 3).map((report) => report.name)).toEqual(['TypeError', 'RangeError', 'a thrown number']);
  });
});

describe('caught', () => {
  beforeEach(() => vi.spyOn(console, 'error').mockImplementation(() => undefined));
  afterEach(() => vi.restoreAllMocks());

  it('reports what the page was doing, and the same error once', () => {
    const sent: PageErrorMessage[] = [];
    reportErrors(new EventTarget(), (report) => sent.push(report));

    caught('drawing a diagram', thrownError(1));
    caught('drawing a diagram', thrownError(1));
    caught('saving a diagram', thrownError(1));

    expect(sent.map((report) => report.doing)).toEqual(['drawing a diagram', 'saving a diagram']);
    expect(JSON.stringify(sent)).not.toContain('Sow beans');
  });

  it('has a limit of its own, which leaves room for errors nothing caught', () => {
    const target = new EventTarget();
    const sent: PageErrorMessage[] = [];
    reportErrors(target, (report) => sent.push(report));

    for (let i = 1; i <= mostReports + 5; i += 1) {
      const error = thrownError(1);
      error.name = `Error${i}`;
      caught('drawing a diagram', error);
    }

    expect(sent).toHaveLength(mostReports);
    target.dispatchEvent(Object.assign(new Event('unhandledrejection'), { reason: new RangeError('too far') }));
    expect(sent.at(-1)).toMatchObject({ name: 'RangeError' });
    expect(sent.at(-1)).not.toHaveProperty('doing');
  });
});
