// Writes a front matter property's new value as YAML or TOML, so it reads back as the same type (docs/SDD.md section
// 12.30). The host detects a type as Obsidian's Automatic type does (section 12.29): in YAML an unquoted `true`, a
// number or a date is read as that type, so text that looks like one is quoted; TOML text is always quoted. Every
// function here is pure, so the editing in properties.ts stays thin.

/** A property's type, as the block's rows name it in `data-property-kind`. */
export type PropertyKind = 'text' | 'list' | 'number' | 'checkbox' | 'date' | 'datetime';

/** The front matter's language, as the block names it in `data-format`. */
export type PropertyFormat = 'yaml' | 'toml';

/** A decimal number, as the host reads one in YAML: `12`, `-0.5`, `1e3`. */
const yamlNumber = /^[-+]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][-+]?[0-9]+)?$/;

/** A decimal number TOML accepts: no leading zeros, and digits on both sides of a point. */
const tomlNumber = /^[-+]?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][-+]?[0-9]+)?$/;

/** A date, `yyyy-MM-dd`. */
const datePattern = /^[0-9]{4}-[0-9]{2}-[0-9]{2}$/;

/** A date and a time, as the host reads one: `2026-03-14T09:30`, with seconds, fractions and a zone optional. */
const dateTimePattern = new RegExp(
  '^[0-9]{4}-[0-9]{2}-[0-9]{2}[Tt ](?:[01][0-9]|2[0-3]):[0-5][0-9]' +
    '(?::[0-5][0-9](?:\\.[0-9]+)?)?(?: ?(?:Z|[-+][0-9]{2}(?::?[0-9]{2})?))?$',
);

/** A date and a time a `datetime-local` box can show: no zone. */
const localDateTime = /^([0-9]{4}-[0-9]{2}-[0-9]{2})[Tt ]([0-9]{2}:[0-9]{2}(?::[0-9]{2})?)$/;

/** Words YAML reads as something other than text, in any of the spellings YAML 1.1 or 1.2 accepts. */
const yamlWords = /^(?:true|false|yes|no|on|off|y|n|null|~)$/i;

/** Characters that may not start a plain YAML scalar, or that would make it mean something else there. */
const yamlIndicators = /^[-?:,[\]{}#&*!|>'"%@`]/;

/**
 * Hashes text with 32-bit FNV-1a over its UTF-16 code units, as the host hashes the front matter it drew.
 * @param text The text.
 * @returns The hash, as eight lower-case hexadecimal digits.
 */
export function contentHash(text: string): string {
  let hash = 0x811c9dc5;
  for (let index = 0; index < text.length; index++) {
    hash = Math.imul(hash ^ text.charCodeAt(index), 0x01000193) >>> 0;
  }

  return hash.toString(16).padStart(8, '0');
}

/**
 * Writes a new value for a property of a type, as the front matter's language writes it.
 * @param text The value as typed, or as a date or time box gives it.
 * @param kind The property's type.
 * @param format The front matter's language.
 * @returns What to write in place of the old value, empty to clear a YAML value, or `undefined` when the text is not
 * a value of that type, so the box stays open.
 */
export function writeValue(text: string, kind: PropertyKind, format: PropertyFormat): string | undefined {
  switch (kind) {
    case 'number':
      return writeTyped(text.trim(), format, format === 'toml' ? tomlNumber : yamlNumber);
    case 'date':
      return writeTyped(text.trim(), format, datePattern);
    case 'datetime':
      return writeDateTime(text.trim(), format);
    case 'text':
      return format === 'toml' ? tomlString(text) : yamlText(text);
    default:
      return undefined;
  }
}

/**
 * Turns a checkbox's value over, keeping how it is spelled: `True` becomes `False`, `TRUE` becomes `FALSE`.
 * @param written The value as the text holds it.
 * @returns The other value.
 */
export function toggled(written: string): string {
  const ticked = written.toLowerCase() === 'true';
  const next = ticked ? 'false' : 'true';
  if (written === written.toUpperCase() && written !== written.toLowerCase()) {
    return next.toUpperCase();
  }

  return /^[A-Z]/.test(written) ? next.charAt(0).toUpperCase() + next.slice(1) : next;
}

/**
 * Gets what a date-and-time box shows for a value: the value with a `T`, or `undefined` when it has a zone, which the
 * box cannot show, so a text box is used instead.
 * @param value The value as the block shows it.
 * @returns The box's value.
 */
export function localDateTimeOf(value: string): string | undefined {
  const parts = localDateTime.exec(value);
  return parts === null ? undefined : `${parts[1] ?? ''}T${parts[2] ?? ''}`;
}

/**
 * Writes a number or a date, which is written as typed when it is one; an empty one clears a YAML value, and TOML has
 * no empty value.
 * @param text The trimmed text.
 * @param format The front matter's language.
 * @param pattern What a value of the type looks like.
 * @returns The value, or `undefined` when it is not one.
 */
function writeTyped(text: string, format: PropertyFormat, pattern: RegExp): string | undefined {
  if (text === '') {
    return format === 'yaml' ? '' : undefined;
  }

  return pattern.test(text) ? text : undefined;
}

/**
 * Writes a date and a time. TOML wants seconds, so a box's `09:30` is written `09:30:00` there.
 * @param text The trimmed text.
 * @param format The front matter's language.
 * @returns The value, or `undefined` when it is not one.
 */
function writeDateTime(text: string, format: PropertyFormat): string | undefined {
  const written = writeTyped(text, format, dateTimePattern);
  if (written === undefined || format === 'yaml' || /T[0-9]{2}:[0-9]{2}:/i.test(written)) {
    return written;
  }

  return /^[0-9-]+[Tt][0-9]{2}:[0-9]{2}$/.test(written) ? `${written}:00` : written;
}

/**
 * Writes text as YAML: plain when YAML would read it back as the same text, and in double quotes otherwise, such as
 * text that looks like a number, a date or `true`, or that holds `: ` or ` #`.
 * @param text The text.
 * @returns The scalar, or nothing for empty text, which clears the value.
 */
export function yamlText(text: string): string {
  if (text === '') {
    return '';
  }

  return isPlainSafe(text) ? text : `"${escapeEach(text, yamlEscape)}"`;
}

/**
 * Writes text as an item of a YAML list in brackets, where a comma, a bracket or a brace would end or open a
 * collection, so text holding one is quoted too.
 * @param text The text, not empty.
 * @returns The scalar.
 */
export function yamlFlowText(text: string): string {
  const written = yamlText(text);
  return written === text && /[,[\]{}]/.test(text) ? `"${escapeEach(text, yamlEscape)}"` : written;
}

/**
 * Writes text as a TOML basic string, in double quotes with escapes.
 * @param text The text.
 * @returns The string.
 */
export function tomlString(text: string): string {
  return `"${escapeEach(text, tomlEscape)}"`;
}

/**
 * Tells whether text can be written as a plain YAML scalar and still be read back as the same text.
 * @param text The text, not empty.
 * @returns Whether it can.
 */
function isPlainSafe(text: string): boolean {
  const looksTyped =
    yamlWords.test(text) || yamlNumber.test(text) || datePattern.test(text) || dateTimePattern.test(text);
  const breaksPlain =
    text.trim() !== text ||
    yamlIndicators.test(text) ||
    text.includes(': ') ||
    text.includes(' #') ||
    text.endsWith(':') ||
    /[\u0000-\u001f\u007f]/.test(text);
  return !looksTyped && !breaksPlain;
}

/**
 * Escapes each character of a double-quoted string.
 * @param text The text.
 * @param escapeOf Gives a character's escape, or `undefined` to keep it.
 * @returns The escaped text, without its quotes.
 */
function escapeEach(text: string, escapeOf: (character: string) => string | undefined): string {
  let written = '';
  for (const character of text) {
    written += escapeOf(character) ?? character;
  }

  return written;
}

/**
 * Gives a character's escape in a YAML double-quoted scalar.
 * @param character The character.
 * @returns The escape, or `undefined` to keep it.
 */
function yamlEscape(character: string): string | undefined {
  return commonEscape(character) ?? controlEscape(character, '\\x', 2);
}

/**
 * Gives a character's escape in a TOML basic string.
 * @param character The character.
 * @returns The escape, or `undefined` to keep it.
 */
function tomlEscape(character: string): string | undefined {
  return commonEscape(character) ?? controlEscape(character, '\\u', 4);
}

/**
 * Gives the escapes YAML and TOML share.
 * @param character The character.
 * @returns The escape, or `undefined` when they share none for it.
 */
function commonEscape(character: string): string | undefined {
  switch (character) {
    case '"':
      return '\\"';
    case '\\':
      return '\\\\';
    case '\n':
      return '\\n';
    case '\r':
      return '\\r';
    case '\t':
      return '\\t';
    default:
      return undefined;
  }
}

/**
 * Escapes a control character by its code.
 * @param character The character.
 * @param prefix The escape's prefix, `\x` or `\u`.
 * @param digits How many hexadecimal digits the escape takes.
 * @returns The escape, or `undefined` for a character that is not a control character.
 */
function controlEscape(character: string, prefix: string, digits: number): string | undefined {
  const code = character.charCodeAt(0);
  const control = code < 0x20 || code === 0x7f;
  return control ? prefix + code.toString(16).toUpperCase().padStart(digits, '0') : undefined;
}
