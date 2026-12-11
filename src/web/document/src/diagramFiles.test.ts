import { describe, expect, it } from 'vitest';
import { diagramSize } from './diagramFiles';

describe('diagramSize', () => {
  it('reads the width and height from the view box', () => {
    expect(diagramSize('-8 -8 412.5 230')).toEqual({ width: 412.5, height: 230 });
  });

  it('reads a view box written with commas', () => {
    expect(diagramSize('0,0,300,200')).toEqual({ width: 300, height: 200 });
  });

  it('gives nothing for a view box with no area', () => {
    expect(diagramSize('0 0 0 200')).toBeUndefined();
  });

  it('gives nothing for a missing view box', () => {
    expect(diagramSize('')).toBeUndefined();
  });
});
