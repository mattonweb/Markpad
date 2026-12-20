// Reads the document page's errors in Markpad's log back to the source (docs/SDD.md section 12.40). The page's scripts
// are built and minified, so a logged frame such as `at a (https://app.markpad/assets/document-B16RWtRM.js:1:96)`
// names a place in the built file. Each release publishes the source maps of its build as
// markpad-<version>-sourcemaps.zip; unzip it, then:
//
//   node src/web/scripts/stack.mjs <the unzipped folder> <a log file>
//
// It prints the log with each frame it can place written as the source file, line and column, such as
// `at a (web/document/src/errors.ts:31:9)`, and every other line as it was. A local build's maps are beside its
// scripts, in each project's Assets/Web folder, for an error logged by that build. Node's own SourceMap reads the
// maps, so the script needs no package.
import { readFileSync, readdirSync } from 'node:fs';
import { SourceMap } from 'node:module';
import { basename, join } from 'node:path';
import { argv, stdout } from 'node:process';
import { fileURLToPath } from 'node:url';

/**
 * A frame's script, line and column, as a stack writes them, with the script's address if it has one:
 * `https://app.markpad/assets/document-B16RWtRM.js:1:96`.
 */
const framePlace = /(?:[a-z]+:\/\/[^\s()]*\/)?([\w.-]+\.js):(\d+):(\d+)/g;

/**
 * Writes a source map's file name for its source as a path from the source tree, without the `../` that lead from
 * the map's folder to it.
 * @param {string} source The source, as the map names it.
 * @returns {string} The path.
 */
function sourcePath(source) {
  return source.replace(/^(\.\.\/)+/, '').replace(/^\.\//, '');
}

/**
 * Rewrites every frame in a text that a source map places, leaving the rest of the text as it is.
 * @param {string} text The log, or any text with frames in it.
 * @param {(script: string) => SourceMap | undefined} mapFor Finds the map of a built script by its file name.
 * @returns {string} The text, with each frame that could be placed written as its source's file, line and column.
 */
export function resolveFrames(text, mapFor) {
  return text.replace(framePlace, (place, script, line, column) => {
    const entry = mapFor(script)?.findEntry(Number(line) - 1, Number(column) - 1);
    if (entry === undefined || entry.originalSource === undefined) {
      return place;
    }

    return `${sourcePath(entry.originalSource)}:${entry.originalLine + 1}:${entry.originalColumn + 1}`;
  });
}

/**
 * Finds every source map under a folder, by the name of the script it maps: `document-B16RWtRM.js.map` maps
 * `document-B16RWtRM.js`.
 * @param {string} folder The folder.
 * @returns {(script: string) => SourceMap | undefined} Finds a script's map, reading it the first time.
 */
export function mapsIn(folder) {
  const files = new Map(
    readdirSync(folder, { recursive: true, withFileTypes: true })
      .filter((entry) => entry.isFile() && entry.name.endsWith('.js.map'))
      .map((entry) => [basename(entry.name, '.map'), join(entry.parentPath, entry.name)]),
  );
  const read = new Map();
  return (script) => {
    const file = files.get(script);
    if (file !== undefined && !read.has(script)) {
      read.set(script, new SourceMap(JSON.parse(readFileSync(file, 'utf8'))));
    }

    return read.get(script);
  };
}

if (argv[1] !== undefined && fileURLToPath(import.meta.url) === argv[1]) {
  const [maps, log] = argv.slice(2);
  if (maps === undefined || log === undefined) {
    console.error('Usage: node stack.mjs <folder of source maps> <log file>');
    process.exitCode = 2;
  } else {
    stdout.write(resolveFrames(readFileSync(log, 'utf8'), mapsIn(maps)));
  }
}
