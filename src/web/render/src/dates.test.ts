import { describe, expect, it } from 'vitest';
import { shownDate } from './dates';

/**
 * Writes a date as a locale does, with the spaces Intl may put before AM or PM made plain.
 * @param kind The property's type.
 * @param text The value as written.
 * @param locale The locale.
 * @returns The date as shown.
 */
function shown(kind: string, text: string, locale: string): string | undefined {
  return shownDate(kind, text, locale)?.replace(/\s/g, ' ');
}

describe('shownDate', () => {
  it.each([
    ['date', '2026-03-14', 'en-US', '3/14/2026'],
    ['date', '2026-03-14', 'en-GB', '14/03/2026'],
    ['date', '2026-03-14', 'de-DE', '14.3.2026'],
    ['datetime', '2026-03-14T09:30', 'en-US', '3/14/2026, 9:30 AM'],
    ['datetime', '2026-03-14 09:30:15', 'en-GB', '14/03/2026, 09:30:15'],
  ])('writes a %s written %j in %s as %j', (kind, text, locale, written) => {
    expect(shown(kind, text, locale)).toBe(written);
  });

  it.each([
    ['date', '14/03/2026'],
    ['date', '2026-02-30'],
    ['datetime', '2026-03-14T09:30Z'],
    ['datetime', '2026-03-14T09:30+01:00'],
    ['text', '2026-03-14'],
  ])('leaves a %s written %j as written', (kind, text) => {
    expect(shownDate(kind, text, 'en-US')).toBeUndefined();
  });
});
