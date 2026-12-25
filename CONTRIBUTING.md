# Contributing to Markpad

How Markpad is built, tested and released. To use Markpad, see the [README](README.md) or
[the website](https://mattonweb.github.io/Markpad/).

## The repository

- `docs/PRD.md` and `docs/SDD.md` — the phase 1 requirements and design, with the milestones that build them.
- `docs/CHECKLIST.md` — the checks run by hand on a clean machine before a release.
- `.github/workflows` — the build on every push, the release workflow, and the website's.
- `src/Markpad.slnx` — the solution. Project names and pinned versions are in `CLAUDE.md`.
- `src/web` — the document page and its drawing scripts, in TypeScript. `dotnet build` builds them.
- `site` — the website at <https://mattonweb.github.io/Markpad/>, plain HTML and CSS.
- `CLAUDE.md` — the working agreement for AI coding sessions in this repository.
- `src/.editorconfig` — the house C# style, a verbatim copy of the one in [Signalbox](https://github.com/mattonweb/Signalbox).

## Built with

- .NET 10 and C# 14.
- [Avalonia](https://avaloniaui.net/) 12.2.1 for the window, with WebView2 showing the document.
- [Markdig](https://github.com/xoofx/markdig) 1.6.0 to parse Markdown,
  [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) 11.0.75 to clean the HTML it writes, and
  [YamlDotNet](https://github.com/aaubry/YamlDotNet) 18.1.2 and [Tomlyn](https://github.com/xoofx/Tomlyn) 2.11.2 to
  read YAML and TOML front matter.
- [CodeMirror](https://codemirror.net/) 6 for editing.
- [KaTeX](https://katex.org/) for math, [Mermaid](https://mermaid.js.org/) for diagrams,
  [highlight.js](https://highlightjs.org/) for code, and
  [github-markdown-css](https://github.com/sindresorhus/github-markdown-css) for the page's look.
- Windows' own spell checker, through COM, for spelling.
- MSTest 4.5.3 and Vitest 5.1.2 for the tests.
- [Velopack](https://velopack.io/) 1.2.161 for the installer and updates.

## Build and test

You need Windows 11, the .NET SDK 10.0.402, the version in `global.json`, and [Node.js](https://nodejs.org/) 26.14.0,
the version in `src/web/.nvmrc`.
Node is only for building: the first build installs the web packages with `npm ci` and bundles the page, and the app
that comes out does not need Node.

```powershell
winget install --id OpenJS.NodeJS.LTS --version 26.14.0 --exact
```

Then build and run the tests:

```powershell
dotnet test src/Markpad.slnx
```

Run Markpad, optionally with files to open. It also brings back the tabs open when it last quit, and when Markpad is
already running, the files open in its window instead:

```powershell
dotnet run --project src/Markpad.Application.Desktop -- notes.md
```

The TypeScript has its own type check and tests:

```powershell
cd src/web; npm run check; npm test
```

If PowerShell refuses to run `npm` because scripts are disabled, use `npm.cmd` instead.

## Releases

Releases are made only by GitHub Actions, never from a developer's machine:

- `.github/workflows/build.yml` builds and runs every test on each push to `main`.
- `.github/workflows/release.yml`, run by hand from the Actions tab on `main`, gives the release the next version in
  the form `YYYY.MMdd.N`, runs the build and tests, packs Markpad with [Velopack](https://velopack.io/) for Windows
  and Linux, then tags the commit and publishes the release with the Windows installer, the portable zip, the Linux
  AppImage and the update packages for each, and `markpad-<version>-sourcemaps.zip`, the source maps of the page's
  scripts.

The website and the README link to the installer as
`https://github.com/mattonweb/Markpad/releases/latest/download/MarkpadApp-win-Setup.exe`, which always leads to the
newest release, so neither changes when a version is released. Keep the files' names as Velopack writes them.

### Reading a page error in a log

The document page's errors reach the log with frames in its built, minified scripts, such as
`at l (https://app.markpad/assets/document-BzbiCBqS.js:5:6059)`. To read them back to the source, unzip the source
maps of the release the log came from, then run:

```
node src/web/scripts/stack.mjs <the unzipped folder> <the log file>
```

It prints the log with each frame it can place written as the source's file, line and column. For an error logged by
your own build, give it `src` instead: the build writes the maps beside the scripts, and leaves them out of the app.

## The website

`.github/workflows/pages.yml` publishes `site` to GitHub Pages on each push to `main` that changes it. The site is
plain HTML and CSS with no build step: open `site/index.html` in a browser to see a change. Its screenshots are of an
invented note, taken from a debug build. Pages must be set to deploy from GitHub Actions, in the repository's
Settings › Pages.
