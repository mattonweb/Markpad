import { describe, expect, it } from 'vitest';
import { imageKind, keepsLink } from './richtext';

describe('keepsLink', () => {
  it('keeps links to the web and to email addresses', () => {
    expect(keepsLink('https://example.com/seeds')).toBe(true);
    expect(keepsLink('http://example.com/')).toBe(true);
    expect(keepsLink('mailto:planner@example.com')).toBe(true);
  });

  it('makes a link that leads only somewhere inside Markpad its text', () => {
    expect(keepsLink('#sowing')).toBe(false);
    expect(keepsLink('Seed%20list.md#tomatoes')).toBe(false);
    expect(keepsLink('../Compost.md')).toBe(false);
    expect(keepsLink('https://app.markpad/document.html#sowing')).toBe(false);
    expect(keepsLink('https://resource.markpad/07fe251b/plan.png')).toBe(false);
  });

  it('drops links that run script', () => {
    expect(keepsLink("javascript:alert('sample')")).toBe(false);
  });
});

describe('imageKind', () => {
  it('embeds images Markpad serves from the document folder', () => {
    expect(imageKind('https://resource.markpad/07fe251b/plan.png')).toBe('local');
    expect(imageKind('markpad://resource/07fe251b/plan.png')).toBe('local');
  });

  it('keeps images on the web as links, and embedded ones as they are', () => {
    expect(imageKind('https://example.com/garden.png')).toBe('remote');
    expect(imageKind('data:image/png;base64,iVBORw0KGgo=')).toBe('embedded');
  });

  it('treats an image the renderer could not find as missing', () => {
    expect(imageKind('images/plan.png')).toBe('missing');
  });
});
