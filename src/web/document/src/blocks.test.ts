import { describe, expect, it } from 'vitest';
import { blockAt, visibleRange } from './blocks';

describe('blockAt', () => {
  it('finds the block an offset falls in', () => {
    expect(blockAt([0, 40, 120], 75)).toBe(1);
  });

  it('finds a block by its own start offset', () => {
    expect(blockAt([0, 40, 120], 120)).toBe(2);
  });

  it('gives the first block for an offset before every block, as front matter is', () => {
    expect(blockAt([12, 40], 3)).toBe(0);
  });

  it('gives -1 when there are no blocks', () => {
    expect(blockAt([], 3)).toBe(-1);
  });
});

describe('visibleRange', () => {
  it('gives the first and last blocks that overlap the viewport', () => {
    const boxes = [
      { from: 0, top: -300, bottom: -10 },
      { from: 40, top: -10, bottom: 200 },
      { from: 90, top: 200, bottom: 700 },
      { from: 150, top: 700, bottom: 900 },
    ];
    expect(visibleRange(boxes, 600)).toEqual({ from: 40, to: 90 });
  });

  it('gives nothing when no block is in view', () => {
    expect(visibleRange([{ from: 0, top: 700, bottom: 900 }], 600)).toBeUndefined();
  });
});
