import { ChangeSet, Text } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { shortcutFor, toWireChanges, zoomFor } from './changes';

describe('toWireChanges', () => {
  it('lists an insertion against the text before it', () => {
    const changes = ChangeSet.of({ from: 4, insert: 'broad ' }, 10);
    expect(toWireChanges(changes)).toEqual([{ from: 4, to: 4, insert: 'broad ' }]);
  });

  it('lists a composed batch against the text before the batch, in order', () => {
    const text = Text.of(['Beans and peas']);
    const first = ChangeSet.of({ from: 0, to: 5, insert: 'Kale' }, text.length);
    const second = ChangeSet.of({ from: first.newLength, insert: '!' }, first.newLength);
    const batch = first.compose(second);
    expect(toWireChanges(batch)).toEqual([
      { from: 0, to: 5, insert: 'Kale' },
      { from: 14, to: 14, insert: '!' },
    ]);
    expect(batch.apply(text).toString()).toBe('Kale and peas!');
  });

  it('keeps a line break as one character', () => {
    const changes = ChangeSet.of({ from: 2, insert: '\n' }, 4);
    expect(toWireChanges(changes)).toEqual([{ from: 2, to: 2, insert: '\n' }]);
  });
});

describe('shortcutFor', () => {
  const press = (key: string, shiftKey = false, altKey = false) => ({ key, ctrlKey: true, shiftKey, altKey });

  it('finds each app command', () => {
    expect(shortcutFor(press('s'))).toBe('save');
    expect(shortcutFor(press('S', true))).toBe('saveAs');
    expect(shortcutFor(press('o'))).toBe('open');
    expect(shortcutFor(press('n'))).toBe('newTab');
    expect(shortcutFor(press('w'))).toBe('closeTab');
    expect(shortcutFor(press(','))).toBe('settings');
    expect(shortcutFor(press('p'))).toBe('print');
    expect(shortcutFor(press('e'))).toBe('toggleMode');
    expect(shortcutFor(press('E', true))).toBe('toggleSource');
    expect(shortcutFor(press('Tab'))).toBe('nextTab');
    expect(shortcutFor(press('Tab', true))).toBe('previousTab');
  });

  it('zooms with plus and minus, shifted or not', () => {
    expect(shortcutFor(press('='))).toBe('zoomIn');
    expect(shortcutFor(press('+', true))).toBe('zoomIn');
    expect(shortcutFor(press('-'))).toBe('zoomOut');
    expect(shortcutFor(press('0'))).toBeUndefined();
  });

  it('leaves editing keys to the editor', () => {
    expect(shortcutFor(press('z'))).toBeUndefined();
    expect(shortcutFor(press('f'))).toBeUndefined();
    expect(shortcutFor(press('o', false, true))).toBeUndefined();
    expect(shortcutFor({ key: 's', ctrlKey: false, shiftKey: false, altKey: false })).toBeUndefined();
  });
});

describe('zoomFor', () => {
  it('zooms in when Ctrl and the wheel turn up, and out when it turns down', () => {
    expect(zoomFor({ ctrlKey: true, deltaY: -100 })).toBe('zoomIn');
    expect(zoomFor({ ctrlKey: true, deltaY: 3 })).toBe('zoomOut');
  });

  it('leaves a turn without Ctrl, or a sideways one, to scroll', () => {
    expect(zoomFor({ ctrlKey: false, deltaY: -100 })).toBeUndefined();
    expect(zoomFor({ ctrlKey: true, deltaY: 0 })).toBeUndefined();
  });
});
