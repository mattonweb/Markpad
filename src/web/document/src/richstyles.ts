// The styles a rich-text copy carries (PRD EXP-5). Pasted HTML keeps no style sheet, so each element of the copy
// carries the styles it is drawn with in its own style attribute. The copy is laid out in a hidden frame that has the
// page's styles in their light colors only, since email and documents are white whatever Windows' theme is, and each
// element's drawn styles are read from there.

/** A way to read an element's drawn value of a style, by the style's name. */
export type StyleValues = (name: string) => string;

/** How a style sheet's media condition applies in the copy: not at all, always, or when it matches in the frame. */
export type MediaUse = 'skip' | 'always' | 'when';

/** The width the copy is laid out at, in CSS pixels, so a wide image keeps to a page's width. */
const copyWidth = 760;

const xhtml = 'http://www.w3.org/1999/xhtml';

/** Styles that pass from parent to child, which an element carries only where it differs from its parent. */
const inheritedStyles = [
  'color',
  'font-family',
  'font-size',
  'font-style',
  'font-weight',
  'line-height',
  'text-align',
  'white-space',
  'list-style-type',
  'border-collapse',
] as const;

const sides = ['top', 'right', 'bottom', 'left'] as const;

/** The displays that make a block, which keeps its margins, even zero ones, over a word processor's own. */
const blockDisplays = new Set(['block', 'list-item', 'table', 'flow-root', 'flex', 'grid']);

/** The attributes the copy keeps: everything else is the page's own, such as classes, ids and data. */
const keptAttributes = new Set(['href', 'src', 'alt', 'width', 'height', 'colspan', 'rowspan', 'start', 'style']);

/** Font names that only style sheets know, which a word processor would take as a missing font. */
const styleSheetFonts = new Set([
  '-apple-system',
  'blinkmacsystemfont',
  'system-ui',
  'ui-monospace',
  'ui-sans-serif',
  'ui-serif',
  'ui-rounded',
]);

/** The hidden frame's document, once it is made. */
let frameDocument: Document | undefined;

/**
 * Writes the styles an element carries in the copy: the inherited ones that differ from its parent's, a block's
 * margins, and the padding, background, borders and lines that draw something.
 * @param own The element's drawn styles.
 * @param parent Its parent's, or undefined for the copy's outermost element, which carries every inherited style.
 * @param block Whether the element is a block.
 * @returns The declarations, for its style attribute.
 */
export function declarations(own: StyleValues, parent: StyleValues | undefined, block: boolean): string {
  const written: string[] = [];
  for (const name of inheritedStyles) {
    const value = own(name);
    if (parent === undefined || value !== parent(name)) {
      written.push(`${name}: ${portable(name, value)}`);
    }
  }

  for (const side of sides) {
    const margin = own(`margin-${side}`);
    if (block || margin !== '0px') {
      written.push(`margin-${side}: ${margin}`);
    }
  }

  for (const side of sides) {
    const padding = own(`padding-${side}`);
    if (padding !== '0px') {
      written.push(`padding-${side}: ${padding}`);
    }
  }

  for (const side of sides) {
    const style = own(`border-${side}-style`);
    if (style !== 'none' && style !== 'hidden') {
      const color = opaqueColor(own(`border-${side}-color`));
      written.push(`border-${side}: ${own(`border-${side}-width`)} ${style} ${color}`);
    }
  }

  const background = own('background-color');
  if (!isTransparent(background)) {
    written.push(`background-color: ${opaqueColor(background)}`);
  }

  const lines = own('text-decoration-line');
  if (lines !== 'none' && lines !== '') {
    written.push(`text-decoration: ${lines}`);
  }

  return written.join('; ');
}

/**
 * Gives a color without transparency, as it shows over white: word processors and mail programs drop colors that
 * have it.
 * @param color A drawn color, as `rgb(…)` or `rgba(…)`.
 * @returns The color as `#rrggbb`, or as given when it is in another form.
 */
export function opaqueColor(color: string): string {
  const channels = colorChannels(color);
  if (channels === undefined) {
    return color;
  }

  const [red, green, blue, alpha] = channels;
  const hex = [red, green, blue]
    .map((channel) => Math.round(channel * alpha + 255 * (1 - alpha)).toString(16).padStart(2, '0'))
    .join('');
  return '#' + hex;
}

/**
 * Leaves out the font names only style sheets know, and quotes the rest with single quotes, which a style attribute
 * holds without escaping.
 * @param family A drawn font family list.
 * @returns The list a word processor can read.
 */
export function portableFonts(family: string): string {
  return family
    .split(',')
    .map((name) => name.trim().replace(/^["']|["']$/g, ''))
    .filter((name) => name !== '' && !styleSheetFonts.has(name.toLowerCase()))
    .map((name) => (/^[\w-]+$/.test(name) ? name : `'${name}'`))
    .join(', ');
}

/**
 * Decides how a style sheet's media condition applies to the copy. Dark styles never do; print and light styles
 * always do, as paper and the copy are both white; any other condition applies when it matches in the frame.
 * @param condition The condition, as `@media` or `@import` gives it.
 * @returns How it applies.
 */
export function mediaUse(condition: string): MediaUse {
  const text = condition.toLowerCase();
  if (/prefers-color-scheme:\s*dark/.test(text)) {
    return 'skip';
  }

  return text.trim() === '' || text.trim() === 'all' || /\bprint\b|prefers-color-scheme:\s*light/.test(text)
    ? 'always'
    : 'when';
}

/**
 * Gets the hidden frame the copy is laid out in, made the first time it is needed with the page's styles in their
 * light colors.
 * @returns The frame's document.
 */
export function copyFrame(): Document {
  if (frameDocument !== undefined) {
    return frameDocument;
  }

  const frame = document.createElement('iframe');
  frame.setAttribute('aria-hidden', 'true');
  frame.tabIndex = -1;
  frame.style.cssText = `position: fixed; top: 0; left: -${copyWidth * 4}px; width: ${copyWidth}px; height: 600px;`;
  document.body.append(frame);
  const made = frame.contentDocument as Document;
  // A frame with no address holds a document in quirks mode, where tables do not inherit text styles.
  made.open();
  made.write('<!doctype html><html><head></head><body></body></html>');
  made.close();
  const sheet = made.createElement('style');
  sheet.textContent = [...document.styleSheets].map((styles) => rulesText(styles.cssRules)).join('\n');
  made.head.append(sheet);
  made.documentElement.style.colorScheme = 'light';
  made.body.style.cssText = 'margin: 0; background-color: #ffffff;';
  frameDocument = made;
  return made;
}

/**
 * Writes each element's drawn styles into its style attribute, and drops what the copy does not keep: elements
 * that are not drawn, and the page's own attributes. An image keeps the size it is drawn at. Math, in MathML, keeps
 * its own markup.
 * @param root The copy's outermost element, laid out in the frame.
 */
export function inlineStyles(root: HTMLElement): void {
  const view = root.ownerDocument.defaultView as Window;
  const hidden: Element[] = [];
  const styled: [Element, string][] = [];
  const sizes: [Element, DOMRect][] = [];
  for (const element of [root, ...root.querySelectorAll('*')]) {
    if (element.namespaceURI !== xhtml) {
      continue;
    }

    const own = view.getComputedStyle(element);
    if (own.display === 'none') {
      hidden.push(element);
      continue;
    }

    const parent = element === root || element.parentElement === null
      ? undefined
      : view.getComputedStyle(element.parentElement);
    const values = (name: string): string => own.getPropertyValue(name);
    const parentValues = parent === undefined ? undefined : (name: string): string => parent.getPropertyValue(name);
    styled.push([element, declarations(values, parentValues, blockDisplays.has(own.display))]);
    if (element.tagName === 'IMG') {
      sizes.push([element, element.getBoundingClientRect()]);
    }
  }

  for (const [element, style] of styled) {
    for (const name of element.getAttributeNames().filter((attribute) => !keptAttributes.has(attribute))) {
      element.removeAttribute(name);
    }

    if (style === '') {
      element.removeAttribute('style');
    } else {
      element.setAttribute('style', style);
    }
  }

  for (const [image, box] of sizes.filter(([, drawn]) => drawn.width > 0 && drawn.height > 0)) {
    image.setAttribute('width', String(Math.round(box.width)));
    image.setAttribute('height', String(Math.round(box.height)));
  }

  hidden.forEach((element) => element.remove());
}

/**
 * Writes a style sheet's rules for the frame, as `mediaUse` decides for each condition. Fonts are left out: math,
 * which uses KaTeX's, goes into the copy as MathML.
 * @param rules The rules.
 * @returns Their text.
 */
function rulesText(rules: CSSRuleList): string {
  const written: string[] = [];
  for (const rule of rules) {
    if (rule instanceof CSSImportRule) {
      written.push(conditional(rule.media.mediaText, rule.styleSheet?.cssRules));
    } else if (rule instanceof CSSMediaRule) {
      written.push(conditional(rule.conditionText, rule.cssRules));
    } else if (!(rule instanceof CSSFontFaceRule)) {
      written.push(rule.cssText);
    }
  }

  return written.join('\n');
}

/**
 * Writes the rules under a media condition, as the condition applies to the copy.
 * @param condition The condition.
 * @param rules The rules, or undefined when they could not be read.
 * @returns Their text.
 */
function conditional(condition: string, rules: CSSRuleList | undefined): string {
  const use = mediaUse(condition);
  if (rules === undefined || use === 'skip') {
    return '';
  }

  const text = rulesText(rules);
  return use === 'always' ? text : `@media ${condition} {\n${text}\n}`;
}

/**
 * Writes a style's value in the form the copy carries.
 * @param name The style's name.
 * @param value Its drawn value.
 * @returns The value to write.
 */
function portable(name: string, value: string): string {
  if (name === 'color') {
    return opaqueColor(value);
  }

  if (name === 'text-align') {
    return portableAlignment(value);
  }

  return name === 'font-family' ? portableFonts(value) : value;
}

/**
 * Writes a text alignment as a word processor reads it: by side, not by the direction of the text, and without
 * the browser's own prefix.
 * @param value The drawn alignment.
 * @returns The alignment.
 */
function portableAlignment(value: string): string {
  const side = value.replace(/^-webkit-/, '');
  if (side === 'start') {
    return 'left';
  }

  return side === 'end' ? 'right' : side;
}

/**
 * Reads a drawn color's channels.
 * @param color The color, as `rgb(…)` or `rgba(…)`.
 * @returns Red, green and blue from 0 to 255 and alpha from 0 to 1, or undefined for a color in another form.
 */
function colorChannels(color: string): [number, number, number, number] | undefined {
  const match = /^rgba?\(\s*([\d.]+)[\s,]+([\d.]+)[\s,]+([\d.]+)(?:\s*[,/]\s*([\d.]+%?))?\s*\)$/.exec(color.trim());
  if (match === null) {
    return undefined;
  }

  const alphaText = match[4] ?? '1';
  const alpha = alphaText.endsWith('%') ? Number(alphaText.slice(0, -1)) / 100 : Number(alphaText);
  return [Number(match[1]), Number(match[2]), Number(match[3]), alpha];
}

/**
 * Says whether a drawn color is fully transparent, as a background that paints nothing is.
 * @param color The color.
 * @returns Whether it is.
 */
function isTransparent(color: string): boolean {
  return color === 'transparent' || colorChannels(color)?.[3] === 0;
}
