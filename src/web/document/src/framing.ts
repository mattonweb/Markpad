// Where the viewer draws a picture (PRD IMG-10): its scale and its offset in the viewer, as plain functions so they
// can be tested without a browser. A picture opens at its own size when it fits and shrunk to fit when it does not,
// clear of the zoom buttons, zooms about the pointer, and pans only as far as keeps it in view.

/** A width and a height, in CSS pixels. */
export interface Size {
  readonly width: number;
  readonly height: number;
}

/** A point in the viewer, in CSS pixels from its top left corner. */
export interface Point {
  readonly x: number;
  readonly y: number;
}

/** How the picture is drawn: its scale, and where its top left corner sits in the viewer. */
export interface Framing {
  readonly scale: number;
  readonly x: number;
  readonly y: number;
}

/** The largest scale the viewer zooms to. */
export const maxScale = 8;

/** How much one zoom step, by a key or a button, scales the picture. */
export const zoomStep = 1.25;

/** The space left around a fitted picture: at the sides, and above and below, where the zoom buttons are. */
const fitMargin = { side: 24, end: 56 };

/**
 * Gets the scale a picture opens at: its own size when it fits the area, less a margin, and smaller when it does not.
 * @param picture The picture's own size.
 * @param area The area it is shown in.
 * @returns The scale, at most 1.
 */
export function fitScale(picture: Size, area: Size): number {
  if (picture.width <= 0 || picture.height <= 0) {
    return 1;
  }

  const width = Math.max(1, area.width - 2 * fitMargin.side);
  const height = Math.max(1, area.height - 2 * fitMargin.end);
  return Math.min(1, width / picture.width, height / picture.height);
}

/**
 * Places a picture so it stays in view: centered along a side it is narrower than the area, and with no gap at
 * either edge along a side it is wider.
 * @param framing The scale and the offset wanted.
 * @param picture The picture's own size.
 * @param area The area it is shown in.
 * @returns The framing, moved into view.
 */
export function keptInView(framing: Framing, picture: Size, area: Size): Framing {
  return {
    scale: framing.scale,
    x: offsetInView(framing.x, picture.width * framing.scale, area.width),
    y: offsetInView(framing.y, picture.height * framing.scale, area.height),
  };
}

/**
 * Places one side of a picture so it stays in view.
 * @param offset The offset wanted.
 * @param drawn The picture's drawn length along this side.
 * @param area The area's length along this side.
 * @returns The offset.
 */
function offsetInView(offset: number, drawn: number, area: number): number {
  if (drawn <= area) {
    return (area - drawn) / 2;
  }

  return Math.min(0, Math.max(area - drawn, offset));
}

/**
 * Frames a picture at a scale, centered in the area.
 * @param scale The scale.
 * @param picture The picture's own size.
 * @param area The area it is shown in.
 * @returns The framing.
 */
export function centered(scale: number, picture: Size, area: Size): Framing {
  return {
    scale,
    x: (area.width - picture.width * scale) / 2,
    y: (area.height - picture.height * scale) / 2,
  };
}

/**
 * Zooms about a point, which keeps the part of the picture under it in place, as far as the limits allow.
 * @param framing The framing now.
 * @param scale The scale wanted.
 * @param point The point to zoom about.
 * @param picture The picture's own size.
 * @param area The area it is shown in.
 * @returns The new framing, kept in view.
 */
export function zoomedAt(framing: Framing, scale: number, point: Point, picture: Size, area: Size): Framing {
  // The picture never zooms out past the scale it opened at, so it never shrinks to a speck.
  const next = Math.min(maxScale, Math.max(fitScale(picture, area), scale));
  const ratio = next / framing.scale;
  const x = point.x - (point.x - framing.x) * ratio;
  const y = point.y - (point.y - framing.y) * ratio;
  return keptInView({ scale: next, x, y }, picture, area);
}

/**
 * Gets the scale a double-click switches to: the picture's own size, and from there the opening scale, or twice the
 * size for a picture that opened at its own size.
 * @param scale The scale now.
 * @param picture The picture's own size.
 * @param area The area it is shown in.
 * @returns The scale.
 */
export function toggledScale(scale: number, picture: Size, area: Size): number {
  if (Math.abs(scale - 1) >= 0.001) {
    return 1;
  }

  const fit = fitScale(picture, area);
  return fit < 1 ? fit : 2;
}
