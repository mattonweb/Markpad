// Shows the dates in a properties block in the system's format, as Obsidian does (docs/SDD.md section 12.30): each
// date, and each date and time with no zone, is written with the browser's date formatter in its own locale, which
// WebView2 takes from Windows' display language, as `3/14/2026` or `3/14/2026, 9:30 AM` in English (United States).
// The value as written stays on the value's element as `data-value`, for the editing in Live Preview; a value with a
// zone, which has no one local time to show, stays as written.

/** A date, `yyyy-MM-dd`. */
const datePattern = /^([0-9]{4})-([0-9]{2})-([0-9]{2})$/;

/** A date and a time with no zone, with a `T` or a space between them. */
const dateTimePattern = /^([0-9]{4})-([0-9]{2})-([0-9]{2})[Tt ]([0-9]{2}):([0-9]{2})(?::([0-9]{2})(?:\.[0-9]+)?)?$/;

/**
 * Writes a value of a property's type as the locale writes a date, with the year in full.
 * @param kind The property's type, as its row names it.
 * @param text The value as written.
 * @param locale The locale, or `undefined` for the browser's own.
 * @returns The date as the locale writes it, or `undefined` when the value is not a date or a time with no zone.
 */
export function shownDate(kind: string | undefined, text: string, locale?: string): string | undefined {
  const parts = (kind === 'date' ? datePattern : kind === 'datetime' ? dateTimePattern : undefined)?.exec(text);
  if (parts === null || parts === undefined) {
    return undefined;
  }

  const [year, month, day, hour, minute, second] = parts.slice(1).map((part) => Number(part ?? 0));
  const date = new Date(year ?? 0, (month ?? 1) - 1, day ?? 1, hour ?? 0, minute ?? 0, second ?? 0);
  if (date.getMonth() !== (month ?? 1) - 1 || date.getDate() !== day) {
    return undefined;
  }

  const seconds: Intl.DateTimeFormatOptions = parts[6] === undefined ? {} : { second: '2-digit' };
  const clock: Intl.DateTimeFormatOptions = { hour: hourStyle(locale), minute: '2-digit', ...seconds };
  const time = kind === 'datetime' ? clock : {};
  return new Intl.DateTimeFormat(locale, { year: 'numeric', month: 'numeric', day: 'numeric', ...time }).format(date);
}

/**
 * Gets how a locale writes the hour: with two digits on a 24-hour clock, as `09:30`, and as it is on a 12-hour one,
 * as `9:30 AM`.
 * @param locale The locale, or `undefined` for the browser's own.
 * @returns The hour's style.
 */
function hourStyle(locale: string | undefined): '2-digit' | 'numeric' {
  const cycle = new Intl.DateTimeFormat(locale, { hour: 'numeric' }).resolvedOptions().hourCycle;
  return cycle === 'h23' || cycle === 'h24' ? '2-digit' : 'numeric';
}

/**
 * Writes the dates of every properties block under the root in the system's format, skipping those already written.
 * @param root The rendered HTML's container.
 */
export function drawDates(root: ParentNode): void {
  const rows = root.querySelectorAll<HTMLElement>(
    '.markdown-properties tr[data-property-kind="date"], .markdown-properties tr[data-property-kind="datetime"]',
  );
  for (const row of rows) {
    const value = row.querySelector<HTMLElement>('td > .markdown-properties-value:not([data-value])');
    const text = value?.textContent ?? '';
    const shown = shownDate(row.dataset['propertyKind'], text);
    if (value === null || shown === undefined) {
      continue;
    }

    value.dataset['value'] = text;
    value.title = text;
    value.textContent = shown;
  }
}
