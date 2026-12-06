# Markpad

A Markdown viewer and editor for opening, editing and exporting `.md` files.

- `docs/PRD.md` and `docs/SDD.md` — the phase 1 requirements and design, with the milestones that build them.
- `docs/CHECKLIST.md` — the checks run by hand on a clean machine before a release.
- `scripts/pack.ps1` — builds the installer.
- `src/Markpad.slnx` — the solution. Project names and pinned versions are in `CLAUDE.md`.
- `src/web` — the document page and its drawing scripts, in TypeScript. `dotnet build` builds them.
- `CLAUDE.md` — the working agreement for AI coding sessions in this repository.
- `src/.editorconfig` — the house C# style, a verbatim copy of the one in [Signalbox](https://github.com/mattonweb/Signalbox).

## Built with

- .NET 10 and C# 14.
- [Avalonia](https://avaloniaui.net/) 12.2.1 for the window, with WebView2 showing the document.
- [Markdig](https://github.com/xoofx/markdig) 1.6.0 to parse Markdown,
  [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) 11.0.75 to clean the HTML it writes, and
  [YamlDotNet](https://github.com/aaubry/YamlDotNet) 18.1.0 to read front matter.
- [CodeMirror](https://codemirror.net/) 6 for editing.
- [KaTeX](https://katex.org/) for math, [Mermaid](https://mermaid.js.org/) for diagrams,
  [highlight.js](https://highlightjs.org/) for code, and
  [github-markdown-css](https://github.com/sindresorhus/github-markdown-css) for the page's look.
- MSTest 4.5.3 and Vitest 5.1.2 for the tests.
- [Velopack](https://velopack.io/) 1.2.161 for the installer.

Export writes HTML that opens offline in any browser: one self-contained file, or a file with a folder beside it
for its images and scripts. The document's ⋮ menu also prints it and exports it as PDF.

## Build and test

You need Windows 11, the .NET 10 SDK and [Node.js](https://nodejs.org/) 26.14.0, the version in `src/web/.nvmrc`.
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

## Building the installer

`scripts/pack.ps1` publishes Markpad for 64-bit Windows with the .NET runtime included, so it runs where no .NET is
installed, and packs it with Velopack's `vpk`, a local .NET tool pinned in `dotnet-tools.json`. It needs what the
build needs, Node included:

```powershell
./scripts/pack.ps1 -Version 1.0.0
```

`artifacts\installer\MarkpadApp-win-Setup.exe` installs Markpad for the current user, with no administrator rights,
into `%LOCALAPPDATA%\MarkpadApp`, adds it to the Start menu, and registers it in Open with and Default apps.
Uninstalling from Installed apps removes the program and the registration, and keeps your tabs and settings. The
installer is not signed, so Windows SmartScreen warns before it runs. Markpad does not update itself.

## Where Markpad keeps your unsaved text

Markpad keeps your open tabs, and any text you have not saved, in `%LOCALAPPDATA%\Markpad\Session\`, so they come
back after a quit, a crash or a Windows restart. That folder stays on your computer: Windows does not roam or sync it,
and Markpad never logs what is in it. Turn off "Keep tabs" in Settings, and quitting asks about unsaved tabs instead.

## Settings

Settings… in the window menu (Ctrl+,) covers the common ones. All of them live in
`%APPDATA%\Markpad\settings.json`, described by `settings.schema.json` beside `Markpad.exe`. A value Markpad cannot use
falls back to its default for that setting only, and Markpad says which. Make Markpad the default app… in the same
menu adds Markpad to Explorer's Open with list for `.md`, `.markdown`, `.txt` and `.log`, for your user only, then
opens Windows' Default apps, where you choose it. The installer adds it to Open with already; a copy built from
source or run from the portable zip needs the menu command.

## License

MIT, see `LICENSE`.
