import { ChangeSet, Text } from '@codemirror/state';
import { describe, expect, it } from 'vitest';
import { ChangeHistory } from './history';

describe('ChangeHistory', () => {
  const text = Text.of(['Sow the beans.']);
  const first = ChangeSet.of({ from: 8, insert: 'broad ' }, text.length);
  const second = ChangeSet.of({ from: 0, to: 3, insert: 'Plant' }, first.newLength);

  it('maps a position through every batch since the version', () => {
    const history = new ChangeHistory();
    history.record(1, first);
    history.record(2, second);
    const changes = history.since(0, 2, undefined, second.newLength);
    expect(changes?.apply(text).toString()).toBe('Plant the broad beans.');
    // 'beans' starts at 8, and after both batches at 16: 'Plant the broad beans.'
    expect(changes?.mapPos(8, 1)).toBe(16);
  });

  it('adds the changes not yet sent', () => {
    const history = new ChangeHistory();
    history.record(1, first);
    const unsent = ChangeSet.of({ from: first.newLength - 1, insert: ' today' }, first.newLength);
    const changes = history.since(0, 1, unsent, unsent.newLength);
    expect(changes?.apply(text).toString()).toBe('Sow the broad beans today.');
  });

  it('gives no change when the map is current', () => {
    const history = new ChangeHistory();
    history.record(1, first);
    const changes = history.since(1, 1, undefined, first.newLength);
    expect(changes?.empty).toBe(true);
    expect(changes?.length).toBe(first.newLength);
  });

  it('refuses a version whose batches it forgot', () => {
    const history = new ChangeHistory();
    history.record(1, first);
    history.record(2, second);
    history.forget(1);
    expect(history.since(0, 2, undefined, second.newLength)).toBeUndefined();
    expect(history.since(1, 2, undefined, second.newLength)?.apply(Text.of([first.apply(text).toString()])).toString())
      .toBe('Plant the broad beans.');
  });

  it('refuses a version newer than the editor has sent', () => {
    const history = new ChangeHistory();
    expect(history.since(3, 2, undefined, 10)).toBeUndefined();
  });
});
