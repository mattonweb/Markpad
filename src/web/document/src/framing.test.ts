import { describe, expect, it } from 'vitest';
import { centered, fitScale, keptInView, maxScale, toggledScale, zoomedAt } from './framing';

// The area less the margins a fitted picture keeps is 800 by 600.
const area = { width: 848, height: 712 };
const small = { width: 200, height: 100 };
const large = { width: 1600, height: 600 };

describe('fitScale', () => {
  it('shows a picture that fits at its own size', () => {
    expect(fitScale(small, area)).toBe(1);
  });

  it('shrinks a picture to fit its longer side', () => {
    expect(fitScale(large, area)).toBe(0.5);
  });

  it('leaves a margin around the picture', () => {
    expect(fitScale({ width: 848, height: 100 }, area)).toBe(800 / 848);
  });

  it('gives 1 for a picture with no size', () => {
    expect(fitScale({ width: 0, height: 0 }, area)).toBe(1);
  });
});

describe('centered', () => {
  it('puts the drawn picture in the middle of the area', () => {
    expect(centered(2, small, area)).toEqual({ scale: 2, x: 224, y: 256 });
  });
});

describe('keptInView', () => {
  it('centers a picture along a side it is narrower than the area', () => {
    expect(keptInView({ scale: 1, x: -50, y: 30 }, small, area)).toEqual({ scale: 1, x: 324, y: 306 });
  });

  it('leaves no gap at the left edge of a wider picture', () => {
    expect(keptInView({ scale: 1, x: 40, y: 0 }, large, area).x).toBe(0);
  });

  it('leaves no gap at the right edge of a wider picture', () => {
    expect(keptInView({ scale: 1, x: -900, y: 0 }, large, area).x).toBe(-752);
  });

  it('keeps an offset that shows the picture edge to edge', () => {
    expect(keptInView({ scale: 1, x: -300, y: 0 }, large, area).x).toBe(-300);
  });
});

describe('zoomedAt', () => {
  it('keeps the point under the pointer in place', () => {
    const framing = zoomedAt({ scale: 1, x: 0, y: 0 }, 2, { x: 400, y: 300 }, large, area);

    expect(framing).toEqual({ scale: 2, x: -400, y: -300 });
  });

  it('zooms no further in than the largest scale', () => {
    expect(zoomedAt({ scale: 1, x: 300, y: 250 }, 100, { x: 400, y: 300 }, small, area).scale).toBe(maxScale);
  });

  it('zooms no further out than the scale the picture opened at', () => {
    expect(zoomedAt({ scale: 1, x: 0, y: 0 }, 0.1, { x: 0, y: 0 }, large, area)).toEqual({ scale: 0.5, x: 24, y: 206 });
  });
});

describe('toggledScale', () => {
  it('goes to full size from any other scale', () => {
    expect(toggledScale(0.5, large, area)).toBe(1);
  });

  it('goes back to the fitted scale from full size when the picture does not fit', () => {
    expect(toggledScale(1, large, area)).toBe(0.5);
  });

  it('goes to twice full size when the picture fits', () => {
    expect(toggledScale(1, small, area)).toBe(2);
  });
});
