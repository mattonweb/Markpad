// Maps between source offsets and the rendered view's blocks, which carry `data-source-from` (docs/SDD.md
// section 4.1). Pure functions, so they test without a browser.

/** A block's source offset and where it sits in the viewport. */
export interface BlockBox {
  readonly from: number;
  readonly top: number;
  readonly bottom: number;
}

/** The source offsets of the first and last blocks in view. */
export interface SourceRange {
  readonly from: number;
  readonly to: number;
}

/**
 * Finds the block holding a source offset: the last block, in document order, that starts at or before it.
 * @param offsets Each block's start offset, in document order.
 * @param position The source offset.
 * @returns The block's index, the first block's when the offset comes before every block, or -1 when there are no
 * blocks.
 */
export function blockAt(offsets: readonly number[], position: number): number {
  const index = offsets.findLastIndex((offset) => offset <= position);
  return offsets.length === 0 ? -1 : Math.max(index, 0);
}

/**
 * Finds the blocks in view.
 * @param boxes Each block's offset and position, in document order.
 * @param viewportHeight The viewport's height.
 * @returns The first and last blocks' offsets, or undefined when no block is in view.
 */
export function visibleRange(boxes: readonly BlockBox[], viewportHeight: number): SourceRange | undefined {
  const visible = boxes.filter((box) => box.bottom > 0 && box.top < viewportHeight);
  const first = visible[0];
  const last = visible.at(-1);
  return first === undefined || last === undefined ? undefined : { from: first.from, to: last.from };
}
