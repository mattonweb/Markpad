import { describe, expect, it } from 'vitest';
import { mayPreview, placePopup } from './linkpreview';

describe('mayPreview', () => {
  it('asks about relative addresses and anchors, never a bare # or addresses with a scheme', () => {
    const addresses = ['Seed%20list.md', '../beds/east.md#sowing', '#sowing', '#', 'https://example.org', ''];
    expect(addresses.map(mayPreview)).toEqual([true, true, true, false, false, false]);
    expect(mayPreview('mailto:a@example.org')).toBe(false);
  });
});

describe('placePopup', () => {
  const link = { left: 100, top: 100, right: 180, bottom: 120 };

  it('places the popup under the link when it fits there', () => {
    expect(placePopup(link, 1200, 800)).toEqual({ left: 100, top: 126, width: 480, height: 360 });
  });

  it('places it above a link near the window bottom, ending just over the link', () => {
    const low = { left: 100, top: 700, right: 180, bottom: 720 };
    expect(placePopup(low, 1200, 800)).toEqual({ left: 100, top: 334, width: 480, height: 360 });
  });

  it('keeps it inside the window at the right, and narrows it in a narrow window', () => {
    const right = { left: 1100, top: 100, right: 1180, bottom: 120 };
    expect(placePopup(right, 1200, 800).left).toBe(1200 - 6 - 480);
    expect(placePopup(link, 300, 800)).toMatchObject({ left: 6, width: 288 });
  });

  it('shortens it to the room there is when neither side has enough', () => {
    expect(placePopup({ left: 10, top: 150, right: 50, bottom: 170 }, 1200, 400)).toEqual({
      left: 10,
      top: 176,
      width: 480,
      height: 218,
    });
  });
});
