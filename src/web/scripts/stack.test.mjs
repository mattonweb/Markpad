import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { SourceMap } from 'node:module';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { mapsIn, resolveFrames } from './stack.mjs';

// A map of an invented two-line build of one source, as a build beside src/Markpad.Application.Desktop names it:
// the first line's columns 1 and 6 come from the source's line 1, columns 1 and 6, and the second line from its
// line 2.
const payload = {
  version: 3,
  file: 'garden-AbC123.js',
  sources: ['../../../../web/document/src/garden.ts'],
  names: [],
  mappings: 'AAAA,KAAK;AACL',
};

describe('resolveFrames', () => {
  const mapFor = (script) => (script === 'garden-AbC123.js' ? new SourceMap(payload) : undefined);

  it('writes each frame a map places as the source file, line and column', () => {
    const log =
      'TypeError, at sow (https://app.markpad/assets/garden-AbC123.js:1:6); ' +
      'at https://app.markpad/assets/garden-AbC123.js:2:1.';
    expect(resolveFrames(log, mapFor)).toBe(
      'TypeError, at sow (web/document/src/garden.ts:1:6); at web/document/src/garden.ts:2:1.',
    );
  });

  it('leaves a frame in a script it has no map for, and the rest of the text, as they were', () => {
    const log = 'at a (https://app.markpad/render/render.js:4:2) on 2026-12-19';
    expect(resolveFrames(log, mapFor)).toBe(log);
  });
});

describe('mapsIn', () => {
  it('finds a map in any folder under the one given, by the script it maps', () => {
    const folder = mkdtempSync(join(tmpdir(), 'markpad-maps-'));
    try {
      mkdirSync(join(folder, 'Document', 'assets'), { recursive: true });
      writeFileSync(join(folder, 'Document', 'assets', 'garden-AbC123.js.map'), JSON.stringify(payload));
      const mapFor = mapsIn(folder);
      expect(mapFor('garden-AbC123.js')?.findEntry(1, 0).originalLine).toBe(1);
      expect(mapFor('render.js')).toBeUndefined();
    } finally {
      rmSync(folder, { recursive: true, force: true });
    }
  });
});
