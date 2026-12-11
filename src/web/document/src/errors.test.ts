import { describe, expect, it } from 'vitest';
import type { PageErrorMessage } from './bridge';
import { errorReport, mostFrames, mostReports, reportErrors } from './errors';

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
