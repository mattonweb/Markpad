# CLAUDE.md — Markpad

## Recent changes (attended edits to this file — read, then carry on)

- **2027-01-01: printed code, dropped files, `.mdown` and `.mkd` (PRD OPEN-1, OPEN-2, OPEN-5, EXP-4).** Code wraps in
  print and PDF (`document.css`). A file dropped on the window's controls (`Views/FileDrops.cs`) or on the page in Read
  mode (`fileDrops.ts`) opens through `DroppedFiles`; the editor still links it, and a folder is refused. A new
  Markdown extension goes in `MarkdownFiles`, `MarkdownNames`, `FilePickers` and `ShellRegistration`.
  `docs/SDD.md` section 12.52 records how.
- **2026-12-26: the toolbar in a table's cell.** A command leaves the focus in the cell's box (`focusText` in
  `bindings.ts`), the page reports the line after every toolbar command so the style list is right, and the style list
  and table picker give the focus back to the page when they close. `docs/SDD.md` section 12.51 records it, with what
  was tried in the app and what still has not been.
- **2026-12-26: typing across lines beside drawn blocks (PRD LIVE-1).** CodeMirror drops the line break after every
  block widget when it reads back a change that crosses lines, so `lineInput.ts` makes those inputs in the text itself.
  Check whether it is still needed when `@codemirror/view` is updated. `docs/SDD.md` section 12.50 records how.
- **2026-12-26: editing code blocks where they are (PRD LIVE-14).** In Live Preview a code block is the editor's own
  text in a box (`codeBlocks.ts`), not a widget: its fences show while the cursor is in it, highlight.js colors it as it
  is typed (`codeColors.ts`), and it has a Copy button (`codeCopy.ts`). Its fence lines and hidden edges are the same
  height, set in `document.css`; `codeKeys.ts` relies on that. `docs/SDD.md` section 12.49 records how.
- **2026-12-26: ticking tasks in Read mode (PRD NAV-9).** A click on a task's checkbox in Read mode edits the text, in
  the tab's kept editor state (`readTasks.ts`, `EditorTabs.setTask`). `TaskBoxes` enables only the document's own
  tasks, and only for `RenderOptions.EnablesTasks`, so export, print and copy are unchanged. `editorTab.ts` and
  `patch.ts` are split out of `editor.ts` and `document.ts`. `docs/SDD.md` section 12.48 records how.
- **2026-12-26: editing a table's cells in place (PRD LIVE-13).** In Live Preview a table stays drawn and a click edits
  one cell (`cellEditor.ts`, which follows the editor's selection); a `</>` button and Ctrl+/ show its source. Each
  keystroke is written to the note at once. `preview.ts` is split into `previewWidgets.ts` and `previewState.ts`.
  `docs/SDD.md` section 12.47 records how.
- **2026-12-24: line endings of a text with no line breaks (PRD EDIT-10, EDIT-17).** An opened file with none takes the
  `newFileLineEnding` setting for its first (`firstEnding` in `IWorkspace.OpenAsync`), the status bar's menu changes it,
  and `session.json` keeps it. `LineEndings` compare `Next` too; `WritesAs` says whether two are written the same.
  `docs/SDD.md` section 12.46 records how.
- **2026-12-23: the format of new files (PRD EDIT-17).** `newFileEncoding` and `newFileLineEnding` choose what a new
  tab is saved as (`NewFileFormats`, passed to `IWorkspace.CreateUntitled`). `LineEndings.Next` is the ending a new
  line takes, even in a text with no line breaks, and the session store keeps it, with empty untitled tabs too.
  `docs/SDD.md` section 12.46 records how.
- **2026-12-23: the errors the page catches, in the log (PRD QUAL-4).** An error the page recovers from, such as a
  diagram Mermaid can't draw, is logged as a warning with what the page was doing: pass it to `caught` in `errors.ts`,
  never to `console.error` alone. CodeMirror's own caught errors go there too. `docs/SDD.md` section 12.45 records how.
- **2026-12-23: the editor in dark mode (PRD UI-1).** Each tab's editor state carries a dark theme while the page is
  dark (`theme.ts`, as `dark` in `EditorPreferences`), with syntax colors, gutter, selection, find panel and cursor to
  match. `docs/SDD.md` section 12.44 records how.
- **2026-12-22: a list of YAML and TOML problems (PRD PLAIN-8).** The status bar's count of problems is a button that
  opens CodeMirror's lint panel under the editor, as Ctrl+Shift+M does, and F8 and Shift+F8 move between problems
  (`problemTools` in `problems.ts`). `docs/SDD.md` section 12.43 records how.
- **2026-12-22: reopening a file in another encoding (PRD EDIT-16).** The status bar's encoding menu ends with Reopen
  with encoding, which reads the file again (`EncodingReopener`, `IWorkspace.ReopenAsync`); the tab keeps to that
  encoding across disk changes and restarts (`DocumentSession.ReadAs`, `readAs` in `session.json`).
  `MainWindowViewModel.cs` is at exactly 500 lines. `docs/SDD.md` section 12.42 records how.
- **2026-12-19: the second window's gaps closed.** A tab dragged to another window keeps its undo history
  (`moves.ts` in the page, `EditHistory` and `HistoryMessageWriter` on the host, carried as `MovedTab`); Untitled
  numbers are free across windows (`TabStripViewModel.UntitledEverywhere`); update checks run in the window used
  last, a closing window's update notice moves to it, and Restart to update counts from any window.
  `docs/SDD.md` section 12.41 records how.
- **2026-12-19: page errors read back to the source.** Both Vite builds write hidden source maps, which
  `WebBuild.targets` leaves out of the app; `release.yml` publishes them as `markpad-<version>-sourcemaps.zip`, and
  `src/web/scripts/stack.mjs` rewrites a log's frames with them. `docs/SDD.md` section 12.40 records how.
- **2026-12-19: more PDF papers, a custom paper and custom margins.** `pdfPaper` adds A3, B5, Tabloid and
  `custom` (`pdfPaperSize`), and `pdfMargins` adds `custom` (`pdfMarginSides`, one margin per side), both objects of
  millimetres; the settings window shows their number boxes. `docs/SDD.md` section 12.39 records how.
- **2026-12-19: link previews of headings in the same note, and previews inside previews.** `#heading` links
  preview the shown tab, and a link in a popup opens a popup of its own (`linkpreview.ts` keeps them as a stack;
  `previewLink` carries `preview`). `docs/SDD.md` section 12.38 records how.
- **2026-12-19: a second window, by dragging a tab out (PRD TAB-4).** `Views/WindowSet.cs` opens and closes the
  windows, and each window sees the shared workspace through `Services/WindowWorkspace.cs`, which hands its tab order
  to the set. A tab dragged out opens a window; dropped on another window's tab strip, it moves there. Closing one of
  several windows closes its tabs; the next start shows every kept tab in one window. `IWindowServices.Close` is now
  `Quit`. `docs/SDD.md` section 12.37 records how.
- **2026-12-18: pictures with several sizes.** `<picture>`, `<source>`, `srcset`, `sizes` and `media` pass the
  sanitizer, which checks each `srcset` candidate on its own, and `ImageAddressRewriter` resolves each candidate as it
  does `src`, dropping one that is missing or blocked. `docs/SDD.md` section 12.36 records how.
- **2026-12-18: the settings window in tabs.** `SettingsWindow.axaml` has General, Editor and Files tabs down the
  left and a fixed size that fits a 768-pixel-high screen. `docs/SDD.md` section 12.35 records how.
- **2026-12-18: choosing the encoding and line endings (PRD EDIT-10).** The status bar's encoding and line endings
  open menus (`FormatMenus.cs`) that change what the next save writes, through `IWorkspace.ChangeFormat`; the tab is
  modified until saved. `docs/SDD.md` section 12.34 records how.
- **2026-12-18: a lighter icon.** The #'s strokes are half as thick and the # smaller, so the blue band is shorter.
  `BuildIcon.cs` now waits for Edge to write each picture. `docs/SDD.md` section 12.33 records how.
- **2026-12-18: a website, and the README for users.** `site/` is the website at
  <https://mattonweb.github.io/Markpad/>, plain HTML and CSS with a home page and a download page, published by
  `.github/workflows/pages.yml`. The README is now for people who use Markpad, with an Install section; how it is
  built, tested and released moved to `CONTRIBUTING.md`. Both link to the installer as
  `releases/latest/download/MarkpadApp-win-Setup.exe`, so keep Velopack's file names. `docs/SDD.md` section 12.32
  records how.
- **2026-12-18: spell checking (PRD EDIT-15).** `Markpad.Adapter.Spelling` exists, Windows-only in its checker,
  which it reaches through COM: Live Preview and Source underline misspelled prose with Markpad's own marks
  (`spelling.ts`, `spellingWords.ts`), and a right-click on one puts suggestions and Add to dictionary at the top of
  the menu. WebView2's own checking stays off. `checkSpelling` in `settings.json` turns it off. No package was
  added. `docs/SDD.md` section 12.31 records how.
- **2026-12-12: properties, after step D.** Tab moves between the block's boxes; dates show in the system's format
  (`src/web/render/src/dates.ts`, in the render package's `draw`); no edit writes a property's lines or a whole list
  again, so comments stay; the type menu has icons. `docs/SDD.md` section 12.30 records how.
- **2026-12-12: editing properties, step D of four, the last.** The icon's menu in Live Preview has Property type,
  which rewrites the value so the file says the new type and offers only types the value can hold
  (`propertyTypes.ts`, with the menu in `propertyMenu.ts`). `docs/SDD.md` section 12.30 records how.
- **2026-12-12: editing properties, step C of four.** In Live Preview a list's pills have an x and a box after them
  that adds items, a click on a name renames it, the type's icon opens a menu with Remove, and Add property ends the
  block (`propertyLists.ts`, `propertyControls.ts`, with the changes in `propertyEdits.ts` and the shared helpers in
  `propertyBlock.ts`). Braced YAML front matter is offered no Add property. `docs/SDD.md` section 12.30 records how.
- **2026-12-12: editing properties, step B of four.** In Live Preview a property's single value is edited in
  place by its type (`properties.ts`, with the writer in `propertyValues.ts`): a box for text and numbers, the
  browser's pickers for dates and times, a click for a checkbox. `docs/SDD.md` section 12.30 records how.
- **2026-12-12: editing properties, step A of four.** The Live Preview properties block now carries where each
  property is written (`PropertyPlaces`, as `data-` attributes), for the page to edit in place in steps B to D;
  Read mode stays a view. `docs/SDD.md` section 12.30 records the plan and Matt's decisions.
- **2026-12-12: properties drawn as Obsidian draws them.** Each front matter property now has a detected type
  (`PropertyKind`: text, list, number, checkbox, date, date and time), and `render.css` draws the block with an
  icon per type, lists as pills and true or false as a checkbox. Editing in the block is not built yet.
  `docs/SDD.md` section 12.29 records how.
- **2026-12-12: the wrong text after a start with files already open.** A start given files the session already
  held could show one file's text under another's tab; `TabPresenter` now selects a tab on the page only if no
  other tab was presented while its text arrived. `docs/SDD.md` section 12.28 records how.
- **2026-12-12: syntax problems in YAML and TOML files.** `Markpad.Adapter.Markdown` has `ISyntaxChecker`, which
  checks a file with YamlDotNet and Tomlyn, and the editor underlines what it finds, with a gutter mark, the message
  on hover and a count in the status bar (PRD PLAIN-7); `src/web/document` now pins `@codemirror/lint`.
  `MainWindowViewModel.cs` is at exactly 500 lines. `docs/SDD.md` section 12.27 records how.
- **2026-12-11: YAML and TOML files.** `.yml`, `.yaml` and `.toml` open with their syntax colored, in new YAML and TOML
  modes that the status bar switches with plain text, never Markdown (PRD PLAIN-6). `src/web/document` now pins
  `@codemirror/lang-yaml` and `@codemirror/legacy-modes`. "Open with" lists Markpad for them, never as their default.
  `docs/SDD.md` section 12.26 records how.
- **2026-12-11: TOML front matter.** Front matter between `+++` lines, as Hugo writes it, shows as the properties
  table, as YAML front matter does; `Markpad.Adapter.Markdown` now references **Tomlyn** to read it. `docs/SDD.md`
  section 12.25 records how.
- **2026-12-09: Markpad writes a log (PRD QUAL-4).** `Markpad.Adapter.Logging` exists, with
  `Microsoft.Extensions.Logging`; every class logs through an injected `ILogger<T>`, and each adapter that logs
  registers `AddLogging()` itself. The files in `Logs` never take more than 2.5 MB (512 KB a file, seven days), and
  the home folder is written as `~`. Report a problem… in the window menu opens the folder and the bug form in
  `.github/ISSUE_TEMPLATE/bug.yml`. `docs/SDD.md` section 12.12 records how.
- **2026-12-06: Markpad has an icon**, a notepad Matt chose from three designs. The SVG drawings, the built
  `markpad.ico` and `markpad.png`, and `BuildIcon.cs`, which builds them when run by hand with `dotnet run`, are in
  `src/Markpad.Application.Desktop/Assets/Icon`. The exe, both windows and the installer carry it. `docs/SDD.md`
  section 12.10 records how.
- **2026-12-05: milestone 9 added releases and updates.** Matt chose Velopack (PRD open question 2) and asked for
  releases from GitHub Actions and updates in phase 1 (PRD section 6.13). The repository now has a pipeline:
  `.github/workflows/build.yml` tests every push to `main`, and `release.yml`, which Matt runs by hand, versions,
  packs Windows and Linux with `vpk` (pinned in `dotnet-tools.json`), tags the commit and publishes the Windows
  release; the Linux package stays a run artifact. `Markpad.Adapter.Updates` exists, and an installed Markpad updates
  itself from the GitHub releases. The package id is `MarkpadApp`, so uninstalling never deletes
  `%LOCALAPPDATA%\Markpad`. `docs/CHECKLIST.md` is the manual checklist. The first release,
  `2026.1206.1`, is published and installs; releases stay unsigned for now (Matt's choice), so Windows warns before
  the installer runs. The update path has run through the notice and Restart to update (last on 2026-12-11, to
  `2026.1211.2`); the rest of the checklist has not. `docs/SDD.md` section 12.10
  records what differs and what is not built yet.
- **2026-12-05: milestone 9 added printing and PDF.** The document menu has Print…
  (Ctrl+P) and Export as PDF…, both of the tab as Read mode renders it, always in light colors. The document's
  commands moved from the tab's chevron to an Obsidian-style bar above the document, with a read/edit button and a ⋮
  menu. No project or package was added. `docs/SDD.md` section 12.9 records what differs from the design and what
  is not built yet; the installer is the rest of milestone 9. Later the same day, the document became a white page
  on the selected tab's grey, and a chevron in the title bar lists every tab, with Close all.
- **2026-12-05 (unattended session, Matt away): milestone 8 added shell integration and settings.**
  `Markpad.Adapter.Shell` exists (registration, restart registration, the single-instance mutex and pipe), and
  `Markpad.Adapter.Settings` now holds `settings.json` with a schema, beside `state.json`, which also keeps the
  outline's layout. The window has a settings window, and a second start hands its files to the running one. No
  package was added. `docs/SDD.md` section 12.8 records what differs from the design and what is not built yet. The
  layout section below records the new project.
- **2026-12-05 (unattended session, Matt away): milestone 7 added the Obsidian syntax.** Wikilinks, embeds, callouts,
  comments, tags and block identifiers render in Read mode and Live Preview, and wikilinks resolve across a vault.
  Pasted images go in the vault's attachment folder. No project or package was added; `Markpad.Orchestrator.Workspace`
  now references `Markpad.Adapter.Markdown`. `docs/SDD.md` section 12.7 records what differs from the design and what
  is not built yet.
- **2026-12-05 (unattended session, Matt away): milestone 6 added Live Preview.** Markdown opens in Live Preview,
  with the formatting toolbar and menu, table editing, and pasted images saved in an `assets` folder. No project or
  package was added. `docs/SDD.md` section 12.6 records what differs from the design and what is not built yet. The
  layout section below records where attachments live.
- **2026-12-05 (attended session with Matt): a start screen with recent files.** `Markpad.Adapter.Settings` exists
  early, holding only `state.json` and its recent-files list; `docs/SDD.md` section 12.5 records why. The stack and
  layout sections below record it.
- **2026-12-05 (unattended session, Matt away): milestone 5 added editing, tabs and session restore.** The page
  edits with CodeMirror, the window has a tab strip, and quitting keeps every tab for the next start. No project was
  added. `docs/SDD.md` section 12.4 records what differs from the design and what is not built yet. The stack table
  below records the CodeMirror pins.
- **2026-12-05 (unattended session, Matt away): milestone 4 created the export project.**
  `Markpad.Orchestrator.Export` exists, and the window's Export button writes HTML as one file or with a folder.
  `docs/SDD.md` section 12.3 records what differs from the design. No new package was added.
- **2026-12-05 (unattended session, Matt away): milestone 3 created the documents projects.**
  `Markpad.Adapter.Documents`, `Markpad.Orchestrator.Workspace` and `Markpad.Test.Integration` exist, and the window
  opens files through the workspace. `docs/SDD.md` section 12.2 records what differs from the design. The stack and
  layout sections below record the new projects and pins.
- **2026-12-04 (attended session with Matt): milestone 2 created the application.** `Markpad.Application.Desktop`
  and the npm workspace `src/web` exist. `dotnet build` now needs Node (see Stack). The stack and layout sections
  below record the new projects and pins.
- **2026-12-04 (attended session with Matt): milestone 1 created the solution.** `src/Markpad.slnx`,
  `Markpad.Adapter.Markdown` and `Markpad.Test.Unit` exist, build with no warnings, and their tests pass. The stack
  and layout sections below now record the names and the pinned versions. The application project comes in
  milestone 2 (`docs/SDD.md` section 12).
- **2026-12-04 (attended session with Matt): this file was written and the repository set up.** Nothing here has
  run yet. The solution does not exist until the first session creates it; the layout section below says where.

Orientation for Claude Code sessions in this repository. It is **public** and exists for one purpose: Markpad, a
Markdown viewer and editor for opening, editing and exporting `.md` files. It is a side project of Matt's. Build it
so that someone who clones the repository can read it: small, conventional, and explained by its own code and
comments rather than by anything outside the repository.

## Working agreement — Matt commits; you never do

All work happens on `main`. There are no feature branches and no pull requests. The pipeline is GitHub Actions: it
builds and tests each push, and makes a release only when Matt runs the release workflow. You change files in the
working tree, build and test, and stop. **Matt reviews the tree and makes every commit himself, under his own
identity.** A hook (`.claude/hooks/git-guardrail`, `handback` profile) denies `git commit`, `git push`, `git merge`,
`git rebase`, `git reset`, forced or destructive forms of the other git commands, and anything that rewrites history.
If it denies a command you were about to run, that is the agreement working, not a defect: do not look for another
way to make the same change.

- **End every session with a drafted commit message** in the form the `devops-git-conventions` skill gives
  (`.claude/skills/devops-git-conventions/references/commit-messages.md`): a Conventional Commits subject of at most
  72 characters, a body that says why, and a last line that names the verification you ran. Put it in your final
  message so Matt can paste it. Write it in his voice, in the first person or with no actor, since he is the one
  committing. A drafted message with no verification line means the work was not verified, and say so plainly if
  that is the case.
- **Leave the tree in a state that builds.** If you must stop midway, say exactly which files are half done.
- **Never touch files you did not change.** No reformatting passes, no `dotnet format` across the solution unless the
  session asks for it.
- **Read-only git is always fine:** `status`, `diff`, `log`, `show`, `branch`.

**This repository is public: nothing private goes into it.** No keys, no credentials, no connection strings, no
personal data, no reference to any other person's or company's internal systems, and nothing copied from a private
repository. Sample documents are invented and obviously so. If a request would put anything of that kind into the
tree, decline it and say why.

## Stack

- .NET 10 SDK 10.0.402 and C# 14, the versions the house C# skill is written for. `global.json` pins the SDK exactly,
  so a newer one beside it is not used; `build.yml` and `release.yml` name the same version, and all three change
  together.
  `Directory.Build.props` at the repository root holds the settings and analyzers every project shares.
- **User-interface framework: Avalonia 12**, with `Avalonia.Controls.WebView` hosting the document page (Matt,
  2026-12-04; `docs/SDD.md` section 1). On Windows the page's files and images are served through the native
  WebView2 object (route A, `docs/SDD.md` section 4.5).
- **Markdown: Markdig**, with the HTML it writes sanitized by **HtmlSanitizer**, YAML front matter read by
  **YamlDotNet**, and TOML front matter (between `+++` lines) read by **Tomlyn**.
- **Export formats: HTML** (milestone 4), then printing and PDF (milestone 9), as `docs/PRD.md` section 6.10 says.
- **The document page: TypeScript in `src/web`**, an npm workspace built with Vite. `dotnet build` runs it through
  `src/web/WebBuild.targets`, so building needs **Node 26.14.0** (`src/web/.nvmrc`) on the PATH; the built app does
  not. There is no house TypeScript skill yet, so `code-software-standards` applies to the TypeScript as written.
- Tests: MSTest, written as the `code-csharp-mstest` skill describes; Vitest for the TypeScript (`npm test` in
  `src/web`).
- **Pin every dependency to one exact version**, re-checked on NuGet or npm when its project is created, and keep
  this table current. npm packages are pinned in each `package.json` and locked by `src/web/package-lock.json`:

| Package | Version | Used by |
|---|---|---|
| Microsoft.CodeAnalysis.NetAnalyzers | 10.0.404 | Every project (`Directory.Build.props`) |
| SonarAnalyzer.CSharp | 10.38.0.16364 | Every project (`Directory.Build.props`) |
| StyleCop.Analyzers | 1.1.118 | Every project (`Directory.Build.props`); the house pin, see `code-csharp-standards` section 1 |
| Markdig | 1.6.0 | `Markpad.Adapter.Markdown` |
| HtmlSanitizer | 11.0.75 | `Markpad.Adapter.Markdown` |
| YamlDotNet | 18.1.2 | `Markpad.Adapter.Markdown` |
| Tomlyn | 2.11.2 | `Markpad.Adapter.Markdown` (TOML front matter) |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.15 | Every adapter and orchestrator |
| TestableIO.System.IO.Abstractions.Wrappers | 23.1.0 | Every adapter but `Markpad.Adapter.Shell` and `Markpad.Adapter.Spelling` |
| TestableIO.System.IO.Abstractions.TestingHelpers | 23.1.0 | `Markpad.Test.Unit` |
| Microsoft.Extensions.DependencyInjection | 10.0.15 | `Markpad.Application.Desktop`, both test projects |
| Microsoft.Extensions.Logging | 10.0.15, kept on `.DependencyInjection`'s line | `Markpad.Adapter.Logging`, and every adapter that logs: Documents, Settings, Shell, Spelling, Updates |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.1 | `Markpad.Test.Unit` (`FakeTimeProvider`) |
| MSTest | 4.5.3 | Both test projects |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent | 12.2.1 | `Markpad.Application.Desktop` |
| Avalonia.Controls.WebView | 12.1.2 | `Markpad.Application.Desktop` |
| Microsoft.Web.WebView2 | 1.0.4370.26 | `Markpad.Application.Desktop` (route A, without its WPF and WinForms parts) |
| CommunityToolkit.Mvvm | 8.4.2 | `Markpad.Application.Desktop` |
| Velopack | 1.2.161 | `Markpad.Application.Desktop` (the installer's hooks), `Markpad.Adapter.Updates` |
| vpk (local .NET tool) | 1.2.161 | `dotnet-tools.json`, run by `.github/workflows/release.yml` (build only) |
| GitHub Actions: checkout, setup-dotnet, setup-node, upload-artifact, download-artifact | v7.0.1, v6.1.0, v7.2.0, v7.0.2, v8.0.2, each pinned to its commit | `.github/workflows` |
| GitHub Actions: configure-pages, upload-pages-artifact, deploy-pages | v6.0.0, v5.0.1, v5.0.1, each pinned to its commit | `.github/workflows/pages.yml` |
| github-markdown-css, highlight.js, katex, mermaid | 5.9.0, 11.12.0, 0.19.1, 12.4.1 | `src/web/render` |
| morphdom | 2.7.8 | `src/web/document` |
| codemirror, @codemirror/state, view, language, lang-markdown, commands, search, autocomplete | 6.0.2, 6.7.6, 6.44.3, 6.13.1, 6.5.3, 6.11.2, 6.7.3, 6.20.4 | `src/web/document` |
| @lezer/markdown | 1.8.3 | `src/web/document` |
| @codemirror/lang-yaml, @codemirror/legacy-modes | 6.1.3, 6.5.5 | `src/web/document` (YAML and TOML modes) |
| @codemirror/lint | 6.9.8 | `src/web/document` (YAML and TOML problems) |
| typescript, vite, vitest | 7.0.2, 8.4.1, 5.1.2 | `src/web` (build and test only) |

## Layout

```
Directory.Build.props               settings and analyzers every project shares
global.json                         the exact .NET SDK that builds the repository
dotnet-tools.json                   local .NET tools: vpk, which packs the releases
.github/workflows/
  build.yml                         builds and tests every push to main, on Windows
  release.yml                       run by hand: versions, packs Windows and Linux, tags, publishes the release
                                    with the page's source maps
  pages.yml                         publishes site/ to GitHub Pages when it changes on main
.github/ISSUE_TEMPLATE/
  bug.yml                           the bug form Report a problem… opens, with the version and system filled in
README.md                           for people who use Markpad: what it does, Install, updates, settings, problems
CONTRIBUTING.md                     how Markpad is built, tested and released
site/                               the website, plain HTML and CSS; its screenshots are of an invented note
docs/
  BACKLOG.md                        work agreed on but not started; an item leaves it when done
  PRD.md                            phase 1 product requirements
  SDD.md                            phase 1 software design, with the milestones
  CHECKLIST.md                      the manual checklist for a clean machine
src/
  Markpad.slnx                      the one solution file
  Markpad.Application.Desktop/      the Avalonia window, the document page's host and bridge, the settings window,
                                    the installer's hooks, and the composition root (exe: Markpad.exe); the icon,
                                    its drawings and BuildIcon.cs in Assets/Icon; the toolbar's icons, copied from
                                    Fluent UI System Icons with their MIT license, in Assets/Toolbar
  Markpad.Orchestrator.Export/      HTML export, as one file or a file beside a folder, with no user interface
  Markpad.Orchestrator.Workspace/   the open tabs: text, versions, saving, changes on disk, the session store's timing,
                                    pasted and dropped images (into the vault's attachment folder in a vault)
  Markpad.Adapter.Documents/        text files: size and text checks, encodings, line endings, atomic save, watcher,
                                    session store, attachment writes
  Markpad.Adapter.Logging/          the log: rolling files in Logs, 2.5 MB at most, with the home folder written as ~
  Markpad.Adapter.Markdown/         Markdown to sanitized HTML, with the outline and front matter properties;
                                    the Obsidian syntax, and vault link resolution; pasted HTML written as Markdown,
                                    with Quill's license for the code ported from it in Licenses/
  Markpad.Adapter.Settings/         settings.json, read key by key, with its schema in Assets/; app state in
                                    state.json (the recent files and the outline's layout)
  Markpad.Adapter.Shell/            Windows only: per-user registration, restart registration, and the
                                    single-instance mutex and pipe
  Markpad.Adapter.Spelling/         Windows' spell checker through COM: misspelled words, suggestions, Add to
                                    dictionary (Windows only in its checker)
  Markpad.Adapter.Updates/          update checks against the GitHub releases, through Velopack, and installing at quit
  Markpad.Test.Unit/                unit tests; Fixtures/ holds invented sample documents and golden HTML
  Markpad.Test.Integration/         tests in a real temporary folder: atomic save, junctions, the watcher, the store;
                                    and the single-instance mutex and pipe
  web/                              npm workspace: render/ (math, diagrams, highlighting) and document/ (the page)
    scripts/stack.mjs               reads a logged page error back to the source with a release's source maps
    WebBuild.targets                builds a web package and embeds it in the project that imports it
  .editorconfig                     house copy, see below
```

Project names follow the `dotnet-solution-architecture` skill: `Markpad.<Kind>.<Name>`. The solution is `Markpad`
and the application is `Markpad.Application.Desktop`. Every other project in `docs/SDD.md` section 2 is created
by the milestone that first needs it; add each here when it is created.

## Skills: reached by junction, owned by Matt

`.claude/skills/` holds 5 Windows junctions, never copies, each gitignored. They point into the public
[Signalbox](https://github.com/mattonweb/Signalbox) repository, cloned at `C:\Workspace\code\signalbox`; its `REPO-SETUP.md`
explains the mechanism.

| Skill | What it governs |
|---|---|
| `code-software-standards` | The language-neutral half of the house code standards, read before the language skill |
| `code-csharp-standards` | House C# rules: file layout, type taxonomy, method shape, the 500-line ceiling, allowed language features. Its enforceable half is `src/.editorconfig` plus the analyzers |
| `code-csharp-mstest` | How tests are written: naming, assertion patterns, structure |
| `dotnet-solution-architecture` | Which projects exist and what each may reference: `{{solution}}.{{kind}}.{{name}}` naming, the four project kinds, the dependency rules, and the public surface of a class library. Read it before creating a project or adding a project reference |
| `devops-git-conventions` | The commit-message form you draft for Matt, and the SortVer tag form the release workflow uses. Its branch and pull-request sections do not apply here; this repository has no branches, and the pipeline tags the commit Matt releases rather than every merge |

⛔ **Matt owns every skill. Never edit a file under `.claude/skills/`**, however wrong it looks; report the defect in
your final message instead. Each skill there is a Windows junction to another repository, so an edit through it
lands in that repository's working tree.

**Commit scopes (`devops-git-conventions` section 3): one scope per drafted commit, from this list, or none when the
change spans the repository.** `app` (the application), `tests` (the unit tests), `deps` (package updates), `docs`
(`README.md`), `skills` (junctions and their gitignore lines), `charter` (this file). A scope that is not here is
added to this list in its own commit before the commit that uses it; never invented in the message.

**The 500-line ceiling (`code-csharp-standards` section 8): the named-exception list for this repository is
EMPTY**, and the repository starts with no files over it. A file that needs to exceed the ceiling gets its entry
here, with its line count and a reason, in the same session that creates it.

**Solution architecture (`dotnet-solution-architecture` section 7): adoption state `conforming`.** Every project
is created to the standard, and `SolutionArchitectureTests` in `Markpad.Test.Unit` checks project names, reference
directions and each class library's public types. A capability that earns its own project is a
`Markpad.Adapter.<Name>` or a `Markpad.Library.<Name>`; a workflow across capabilities is a
`Markpad.Orchestrator.<Name>`; the Application holds presentation and composition, never application logic. A
change that would break a dependency rule or make an internal type public is declined with the reason.

The house `.editorconfig` (`src/.editorconfig`) and `.gitattributes` are verbatim copies of Signalbox's root files,
applied 2026-12-04. A copy that differs from Signalbox is drift: it is fixed in Signalbox first, never here.

## Session start

1. `git status` and `git log -1` in this repository, so you know what Matt last committed and whether the tree
   already holds uncommitted work from an earlier session. **Uncommitted work is Matt's to commit, not yours to
   discard.** Build on it or ask; never revert it.
2. Read this file in full. If a tool's behavior disagrees with it, stop that thread and report the surprise in your
   final message rather than working around it.
3. If the skills under `.claude/skills/` look stale or missing, say so; Matt pulls Signalbox. Do not pull it yourself.
