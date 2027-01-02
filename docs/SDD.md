# Markpad: software design

Markpad is an Avalonia 12 desktop app on .NET 10: one window of tabs whose document surface is one web page. The page
hosts CodeMirror 6, with one editor state per tab, for Live Preview, source and plain-text editing, and a rendered
view drawn with GitHub's styles, Mermaid, KaTeX and highlight.js. Every tab, saved or not, is kept in a session store
on disk and comes back on the next start. Markdig in C# is the only Markdown parser that decides anything: it produces the rendered view, the
Live Preview decorations, and HTML export, so all three always agree. The source text is the only model of the
document. Every edit is a text change, and saving writes the text back with the encoding and line endings it arrived
with.

| | |
|---|---|
| Status | Draft for review |
| Owner | Matt |
| Written | 2026-12-04 |
| Requirements | [PRD.md](PRD.md); requirement identifiers such as SAVE-2 refer to it |
| Phase | 1: Windows 11, x64 |

## 1. Decisions

| Decision | Choice | Why |
|---|---|---|
| UI framework | Avalonia 12 | Matt's choice (2026-12-04): Windows in phase 1, macOS and Linux kept possible. |
| Editor | CodeMirror 6, in the window's WebView | Matt's choice (2026-12-04). Live Preview is the feature that brings non-technical users in (PRD section 6.5), and CodeMirror's decorations are the proven way to build it on top of plain text. |
| Markdown parser | Markdig, for every decision about structure | CommonMark-compliant, GitHub extensions built in, extensible in C#, BSD-2-Clause. One parser means Read mode, Live Preview and export cannot disagree (PRD LIVE-6). |
| Document surface | One `Avalonia.Controls.WebView` per window; one page; one CodeMirror editor state per tab | WebView2 on Windows (WebKit on macOS, WebKitGTK on Linux). One page keeps one bridge and one startup cost, and switching tabs or modes swaps an editor state instead of loading a page. |
| Images | Resolved and served by Markpad's own code, never by the browser reading folders | PRD section 6.4. On Windows the Application answers the page's requests through the native WebView2 object (route A), which spike 1 confirmed; section 4.5 has the results. |
| HTML export | Plain .NET code, no window or browser | PRD EXP-3. The same renderer as the screen, callable from a command line or another program. |
| Editing model | Text edits only | PRD principle 1. Live Preview changes how text is displayed, never what is saved. |
| Window model | One window of tabs, one process | Matt's choice (2026-12-04), PRD section 6.7. One process owns the session store, recent files and settings without coordination between processes. |
| Unsaved work | A session store holding every tab's unsaved text, written within 2 seconds | Matt's choice (2026-12-04), PRD SESS-1 to SESS-9. It replaces a separate crash-recovery store: a crash, a quit and a Windows restart all restore the same way. |
| File size | 10 MB limit, checked before reading | Matt's choice (2026-12-04), PRD OPEN-10. It bounds every memory, bridge and rendering cost in this design. |
| Packaging | Self-contained, ReadyToRun, per-user install, updated from GitHub releases | PRD QUAL-5 and section 6.13. Velopack installs and updates, as Matt decided PRD open question 2; a GitHub Actions workflow builds and publishes each release (section 12.10). |

### 1.1 Alternatives considered

- **AvaloniaEdit**, a native C# text editor. Rejected once Live Preview became a requirement. Live Preview draws
  tables, math, diagrams and images inside the editor. In AvaloniaEdit each of those would need its own native
  renderer, separate from the rendered view, which would then drift from it. CodeMirror shows them with the same HTML
  and scripts as the rendered view.
- **Letting CodeMirror's own Markdown parser (Lezer) drive Live Preview**, the way most CodeMirror Live Preview
  projects do. Not chosen: every Obsidian extension would then be written twice, in TypeScript for Lezer and in C# for
  Markdig, and the two would disagree at the edges. Lezer still colors source mode, which is cosmetic. It was the
  fallback for inline decorations; spike 6 found the Markdig round trip fast enough (section 4.4).
- **Rich-text WYSIWYG** (a model that writes Markdown back out). Rejected by PRD principle 1. MarkText's history shows
  the cost: files rewritten that the user never edited.
- **MarkView.Avalonia** (MIT) draws Markdig's syntax tree as native Avalonia controls. Reviewed 2026-12-04 at version
  12.4.1. Not chosen:
  - it supports a safe subset of HTML rather than GitHub's;
  - its Mermaid and math are .NET reimplementations with partial coverage;
  - its released version cannot load images beside a local file;
  - it has one maintainer;
  - with CodeMirror in a WebView, a native rendered view would be a second rendering path to keep in step.
- **A JavaScript Markdown parser (markdown-it, remark) for the rendered view.** Rejected: the logic the product
  depends on most would live outside C# and outside the MSTest suite.

## 2. Solution layout

`src/Markpad.slnx`. Projects follow the `dotnet-solution-architecture` skill. The repository's adoption state is
`conforming`, so every dependency and public-surface rule is enforced from the first project. Each project is created
by the milestone that first needs it (section 12), never ahead of it.

| Project | Kind | Owns |
|---|---|---|
| `Markpad.Application.Desktop` | Application | Avalonia host: `Program.Main`, composition root, the window, tab strip, toolbar, outline, status bar, dialogs, the document page and its bridge, single-instance startup. No application logic. |
| `Markpad.Adapter.Markdown` | Adapter | Markdown to HTML and to Live Preview maps: the Markdig pipeline, Obsidian extensions, sanitizing, link and image resolution, reading the images a rendered document references, outline extraction, and the render assets (stylesheets and drawing scripts). |
| `Markpad.Adapter.Documents` | Adapter | Text files on disk: the size limit and text check, reading with encoding and line-ending detection, applying text changes while keeping each line's ending, atomic saving, watching for external changes, writing attachments, and the session store. |
| `Markpad.Adapter.Settings` | Adapter | `settings.json` with per-key validation, plus app state such as recent files and window positions. |
| `Markpad.Adapter.Shell` | Adapter | Windows shell integration: per-user handler registration, the default-apps page, restart registration, and the named pipe that forwards a file path to the running instance. Windows-only, as is the checker in `Markpad.Adapter.Spelling`. |
| `Markpad.Adapter.Updates` | Adapter | Updates through Velopack: checking the repository's GitHub releases, downloading a newer one, and having it installed when Markpad quits. |
| `Markpad.Adapter.Spelling` | Adapter | Windows' spell checker, through COM: whether words are misspelled, the words to write instead, and adding a word to the user's dictionary. Added for spell checking (section 12.31). |
| `Markpad.Adapter.Logging` | Adapter | The log: a `Microsoft.Extensions.Logging` provider that writes rolling files in `Logs`, kept to a fixed size, with the home folder written as `~`. Added after milestone 9 (section 12.12). |
| `Markpad.Orchestrator.Workspace` | Orchestrator | The open tabs and their document sessions across adapters: open, the edited text and its version, modified state, save (and recent files), external-change decisions, writing and restoring the session, pasted and dropped images, closing a tab. |
| `Markpad.Orchestrator.Export` | Orchestrator | Export to HTML, as one file or a file beside a folder, with images embedded or copied, written atomically. References no UI assembly. |
| `Markpad.Test.Unit` | Test | Unit tests for every project above. |
| `Markpad.Test.Integration` | Test | Tests against a real temporary folder: atomic save, file watching, the session store. |

```
Application.Desktop
  ├──> Orchestrator.Workspace ──> Adapter.Documents, Adapter.Settings, Adapter.Markdown
  ├──> Orchestrator.Export ─────> Adapter.Markdown, Adapter.Documents
  ├──> Adapter.Markdown          (rendering and Live Preview maps, one call per update)
  ├──> Adapter.Settings          (settings window)
  ├──> Adapter.Shell             (startup, registration commands)
  ├──> Adapter.Updates           (update checks, installing at quit)
  ├──> Adapter.Spelling          (spell checking, Windows only)
  └──> Adapter.Logging           (registered first; every class logs through ILogger<T>)
```

No Adapter references another Adapter. Libraries from outside the solution play the Library role:
`System.IO.Abstractions` gives the Adapters a file system they can fake in tests, and `TimeProvider` gives every
debounce and timer a clock. No solution-local Library exists until two projects share something these do not cover.

Each class library exposes only `Configuration/`, `Contracts/` and `ServiceCollectionExtensions`; everything else is
`internal`, reached by tests through `InternalsVisibleTo`. A unit test reads every project file and every public type
and fails on a disallowed reference or a public type outside those three places (`dotnet-solution-architecture`
section 8).

### 2.1 The web workspace

`src/web/` is one npm workspace with two TypeScript packages. It is not a .NET project; its build output is embedded
into the two projects that serve it.

| Package | Builds | Embedded in | Used by |
|---|---|---|---|
| `src/web/render/` | `render.js` and the stylesheets: draws math, diagrams and code highlighting inside a container of rendered HTML | `Adapter.Markdown`, `Assets/Web/Render/` | Read mode, Live Preview block widgets, and exported HTML |
| `src/web/document/` | `document.html` and its script: CodeMirror, an editor state per tab, Live Preview decorations, the modes, the bridge | `Application.Desktop`, `Assets/Web/Document/` | The document page in each window |

- Versions are exact in `package.json`, with `package-lock.json` committed and the Node version pinned in
  `.nvmrc`. Bundles are built with Vite and are not committed. `.npmrc` turns off package install scripts.
- `src/web/WebBuild.targets`, imported by each embedding project, runs `npm ci` when `package-lock.json` is newer
  than the installed packages and `npm run build` when the package's sources are newer than its bundle, so
  `dotnet build` builds everything. It embeds the bundle under a manifest prefix (`Markpad/Render/`,
  `Markpad/Document/`) that the project's code reads by. Building needs Node; `CONTRIBUTING.md` says so.
- `render.js` is the only file the page loads up front. Vite splits KaTeX, highlight.js and Mermaid into chunks that
  load the first time a document needs them, and writes KaTeX's fonts as files, because the page's
  Content-Security-Policy refuses `data:` fonts. A library-mode build would have inlined them into a 1.5 MB stylesheet.
  `Adapter.Markdown` serves the bundle's files through `IRenderAssetReader`, by an `AssetPath` that admits only
  plain relative names.
- TypeScript runs in strict mode. There is no house TypeScript skill yet. Until there is, the language-neutral
  `code-software-standards` rules apply to the TypeScript as they do to the C#.

## 3. Runtime overview

```
 Explorer double-click
        │  markpad.exe "C:\notes\plan.md"
        ▼
 ┌──────────────────────┐   pipe: path    ┌──────────────────────────────────────────┐
 │ second process       │ ──────────────> │ running instance                         │
 │ (exits immediately)  │                 │                                          │
 └──────────────────────┘                 │ MainWindow                               │
                                          │  ├ TabStrip, Toolbar, Outline, StatusBar │
                                          │  └ DocumentView: WebView, document page  │
                                          │       ├ CodeMirror: one state per tab    │
                                          │       └ rendered view (Read mode)        │
                                          └──────────────────────────────────────────┘
                                                 ▲ text changes │ renders, maps,
                                                 │  (per tab)   ▼ images
                                          ┌──────────────────────────────────────────┐
                                          │ Workspace (C#): one DocumentSession per  │
                                          │ tab: text, version, line endings,        │
                                          │ modified state ──> session store on disk │
                                          └──────────────────────────────────────────┘
```

- **Startup.** `Program.Main` asks `Adapter.Shell` for the instance channel. If another Markpad owns the pipe, it
  sends the path and exits; the running window opens it in a tab within 0.5 seconds (PRD QUAL-1). Otherwise this
  process becomes the instance: it loads settings, restores the session (section 5.6), adds a tab for the path, and
  shows the window.
- **Opening.** The window creates the WebView2 environment while `Orchestrator.Workspace` reads the selected tab's
  file, so the two slowest steps overlap (PRD QUAL-1). When the page reports `ready`, the host sends it the selected
  tab's text. Other restored tabs stay as names in the tab strip until first selected (PRD SESS-6). A plain-text tab
  shows its first screen of text natively until the page has drawn it (section 3.1).
- **Editing.** The page owns the editor and its undo history. It sends every change to the host, which keeps the
  authoritative copy of the text (section 5.3). Each settled change triggers a render on a background thread, and the
  result goes back to the page: rendered HTML for Read mode, a Live Preview map for Live Preview. A
  newer change cancels an older render, so the latest text always wins and typing never waits.

### 3.1 Startup timing

Spike 4 (2026-12-04) timed a throwaway app built the way Markpad ships: self-contained and ReadyToRun, on Avalonia
12.2.1, with WebView2 reached through route A (section 4.5). `Markpad.Adapter.Markdown` rendered a 100 KB document
on a background thread. A launcher started the app the way a double-click does, 10 times for each case. The machine
was an Intel Core i5-8400H laptop with 8 GB of memory, an NVMe SSD, Windows 11 and WebView2 runtime 158.

| From launch to | Median | Range |
|---|---|---|
| `Main` runs | 113 ms | 105 to 218 ms |
| Avalonia ready | 395 ms | 384 to 500 ms |
| The window's first frame | 542 ms | 526 to 643 ms |
| WebView2 created | 1,098 ms | 1,070 to 1,205 ms |
| 100 KB Markdown rendered on screen | 1,368 ms | 1,339 to 1,472 ms |
| The same, on the first run with a new WebView2 profile (3 runs) | 1,880 ms | 1,505 to 2,009 ms |
| The same, built without ReadyToRun | 1,787 ms | 1,739 to 2,762 ms |
| 100 KB plain text on screen in the page | 1,253 ms | 1,163 to 1,934 ms |
| The first screen of that text drawn natively | 554 ms | 535 to 779 ms |

- **Markdown meets PRD QUAL-1** with about 500 ms to spare. The spike's page had no stylesheet or script beyond the
  bridge, so the real page's own files must load within that margin. The first run after installing is the tight
  case: WebView2 creates its profile then, and one of the 3 runs took 2,009 ms, just over the limit.
- **Creating WebView2 is the largest single step**, about 550 ms after the window's first frame.
- **ReadyToRun saves 350 to 420 ms.**
- **Plain text through the page misses PRD QUAL-6**, so the window draws the first screen of a plain-text file
  natively: a read-only `TextBlock` holding the first lines. It swaps to the page when the page reports the text drawn.
  That met 1 second in every run, which is the measure PRD open question 4 waits on before offering Markpad as the
  default for `.txt`. A `TextBox` holding the whole 100 KB file did not: laying it out held the first frame back to
  about 1.1 seconds.
- **Starting the browser process early does not help.** Creating a second WebView2 environment at the top of `Main`
  made starts 200 to 270 ms slower on this 4-core machine, so the window creates its one environment as before.
- **These are warm-cache figures.** Another app on the machine already had WebView2 running, so the runtime's files
  were in memory; the first start after booting will be slower. The milestone 9 checklist repeats the measurement on
  a clean machine.

## 4. Rendering

### 4.1 Pipeline

`IMarkdownRenderer.Render(MarkdownSource source, DocumentLocation location, RenderOptions options)` returns a
`RenderedDocument`:

| Member | Holds |
|---|---|
| `Body` | Sanitized HTML for the document body, with no `<html>` or `<head>` |
| `Outline` | Headings: level, text, GitHub anchor, source position (PRD NAV-1) |
| `Properties` | Front matter as key and value pairs (PRD GFM-8) |
| `Links` | Resolved and unresolved link targets, for styling and for opening |
| `Images` | Every image the document references, resolved (section 4.5) |

Steps inside the adapter:

1. **Parse** with one Markdig pipeline, built once and reused:
   - advanced extensions, alert blocks, emphasis extras (`==mark==`), emoji, mathematics, diagrams, YAML front
     matter, and GitHub-style auto-identifiers;
   - precise source locations, plus the Markpad extensions in section 4.2.
2. **Annotate.** Every top-level block gets `data-source-from="<offset>"`, used for scroll sync and mode switches
   (PRD EDIT-8).
3. **Render** to HTML.
4. **Sanitize** with HtmlSanitizer against an allow list modeled on GitHub's: no `script`, `style`, `iframe`,
   `object`, `form` or event-handler attributes, and only `http`, `https`, `mailto` and relative links (PRD GFM-9).
   Markpad's own markup, such as `class` and `data-*` attributes on known elements, is allowed explicitly.
5. **Extract** the outline and links from the syntax tree, not from the HTML.

The text Markdig parses is the session text, with every line ending as `\n` (section 5.1). CodeMirror holds the same
text, and both count positions in UTF-16 code units with a line break as one unit. A Markdig source span is therefore
a CodeMirror position with no translation.

Parsing and rendering a 100 KB document is expected to take well under 50 ms; milestone 1 measures it. The rest of
the 300 ms budget in PRD EDIT-2 goes to the debounce (150 ms) and to the browser drawing diagrams and math.

### 4.2 Obsidian extensions

Each extension is a Markdig `IMarkdownExtension` in `Adapter.Markdown`, written in three parts:

- `Parsers/`: inline or block parsers that add syntax-tree nodes (`WikiLinkInline`, `EmbedInline`, `CommentInline`,
  `TagInline`, `BlockReferenceInline`). No HTML knowledge.
- `HtmlRenderers/`: renderers that turn those nodes into HTML.
- `LivePreview/`: the entries each node contributes to a Live Preview map (section 4.4).

| Syntax | Node | HTML |
|---|---|---|
| `[[Note]]`, `[[Note\|label]]`, `[[Note#Heading]]` | `WikiLinkInline` | `<a class="wikilink" data-target="…">`, plus `unresolved` when not found (PRD OBS-1) |
| `![[picture.png\|300]]` | `EmbedInline` (image) | `<img>` with width (PRD OBS-3) |
| `![[Note]]`, `![[Note#Heading]]` | `EmbedInline` (note) | The target rendered recursively in `<div class="embed">`, depth at most 3, cycle detection by resolved path (PRD OBS-7) |
| `> [!type]- Title` | Markdig alert block, extended | `<details>` and `<summary>` when foldable, `<div class="callout">` otherwise; Obsidian's type aliases map to its 13 types (PRD OBS-4) |
| `%%comment%%` | `CommentInline` / comment block | Nothing (PRD OBS-6) |
| `#tag`, `#nested/tag` | `TagInline` | `<span class="tag">` (PRD OBS-8) |
| `^block-id` | `BlockReferenceInline` | `id` on the enclosing block, marker hidden (PRD OBS-9) |

**Link resolution** (PRD OBS-2) belongs to `Adapter.Markdown` and runs through `IFileSystem`:

1. A target containing a path separator is resolved relative to the document's folder.
2. Otherwise the vault root is found: the nearest ancestor of the document with a `.obsidian` folder. Without one,
   the document's folder is the root.
3. A file-name index of the root (Markdown files and attachments, at most 20,000 entries) is built on first use, on
   a background thread, and cached per root. Unlike Obsidian, the index includes folders whose names begin with a
   period, such as `.github/skills` and `.claude/skills`, and folders marked hidden (PRD OPEN-12). It skips only
   `.git`, `.obsidian`, `.trash` and `node_modules`, which hold no notes. It follows junctions and symbolic links,
   and visits each real folder once, so a link loop cannot hang it.
4. Among several matches the shortest path from the root wins, then alphabetical order, as in Obsidian.
5. A miss rebuilds the index once before the link is marked unresolved.

### 4.3 The document page

The window's WebView loads `document.html` once. Each tab is a CodeMirror `EditorState` held by the page, with its own
undo history. Switching tabs hands the editor a different state, which is instant and keeps each tab's cursor,
selection and undo. A tab that has never been selected has no state until it is; the page asks the host for its text
then (PRD SESS-6). Every message about a document carries the tab's `TabId`.

Each tab is in one of four modes (PRD OPEN-7, PLAIN-1):

| Mode | CodeMirror | Rendered view |
|---|---|---|
| Live Preview | Visible, with the Live Preview decorations | Hidden |
| Source | Visible, with Markdown syntax coloring | Beside the editor when the user turns it on |
| Read | Kept and hidden; a ticked task edits it (section 12.48) | Full width |
| Plain text | Visible, with no Markdown extensions loaded: no coloring, no decorations, no rendering | None |

Switching between the Markdown modes keeps the same part of the document in view, using the `data-source-from`
offsets. A plain-text tab is never parsed as Markdown; the status bar's switch to Markdown (PRD PLAIN-2) changes its
mode and starts parsing.

The rendered view receives `Body` and patches it in with morphdom, which keeps scroll position and leaves unchanged
nodes alone. `render.js` then draws math, diagrams and code highlighting in the changed nodes only. It records the
source each drawn element came from, so morphdom keeps a drawing whose source has not changed. Mermaid output is
cached by theme and diagram source, so typing elsewhere does not redraw diagrams; a theme change redraws them all.
Mermaid 12.4.1 bundles its own KaTeX, 0.18.10, for math in diagram labels.

| Render asset | Version (latest on 2026-12-04) | License |
|---|---|---|
| github-markdown-css | 5.9.0 | MIT |
| highlight.js | 11.12.0 | BSD-3-Clause |
| Mermaid | 12.4.1 | MIT |
| KaTeX (with its fonts) | 0.19.1 | MIT |
| morphdom | 2.7.8 | MIT |

**Loading the page.** The page and its assets are served the same way as images (section 4.5): from
`https://app.markpad/` by request interception on route A, or as `file://` pages from the app's install folder on
route B. They cannot be loaded as one HTML string. On Windows the WebView ignores a base address for a string, and
WebView2 limits string pages to about 2 MB, which Mermaid alone exceeds. A Content-Security-Policy allows scripts only
from the page's own origin.

**Keyboard.** While the page has focus, keystrokes go to the WebView, not to Avalonia. The page's keymap therefore
handles every shortcut. Editing commands run in the page; app commands (Save, Open, Close, Find in Read mode, switch
mode) go to the host as `shortcut` messages. One table in the bridge contract lists every shortcut and where it runs,
so the menus and the page cannot disagree.

**Spike 2 results** (2026-12-05), the half a script can measure. A throwaway page with the pinned CodeMirror
packages, Markdown coloring, line numbers, history and the search keymap ran in headless Edge 158.0.4370.61, the
Chromium build the WebView2 runtime on the same machine uses:

- **A 10 MB document** (139,669 lines) is on screen 135 ms after its text arrives: 45 ms to build the state, 37 ms
  for the view, the rest the first frame. Jumping to its end takes 30 ms, and typing in it costs about 1 ms a key.
  Loading in chunks is not needed for the editor; the bridge may still send large text in chunks.
- **Fifty tabs of 100 KB each** take 112 ms to create and about 5 MB of script heap, so every tab keeps its state.
  Handing the view another state and drawing it takes a median of 17 ms (one frame), 38 ms at the 95th percentile,
  and 137 ms at most, the first switch.
- **Fast typing** costs a median of 2.9 ms a key and 22 ms at the 99th percentile on a 100 KB document; 50 ms change
  batches keep up.
- **Checked by hand** (2026-12-11), in the app, with real key presses on invented notes:
  - **Shortcuts reach the host**, from the page and from the tab strip alike: Ctrl+S (the file was written),
    Ctrl+Shift+S, Ctrl+O, Ctrl+N, Ctrl+W, Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+E, Ctrl+Shift+E, Ctrl+P, Ctrl+, and both
    zoom keys. Ctrl+F opens CodeMirror's find bar while editing and WebView2's own find bar in Read mode.
  - **Focus comes back to the page** after the settings window, the print dialog, Open and Save As, each closed
    without acting: the next letter typed went into the note.
  - **A click on a tab left focus on the tab strip:** the tab showed, but letters typed next went nowhere until the
    page was clicked. Fixed the same day (section 12.22). Tab walks the title bar, the breadcrumb and each toolbar
    button, then enters the page; there Tab indents, as CodeMirror does, and Esc then Tab leaves it, so the keyboard
    is never trapped.
  - **Hidden folders did not show in the Open dialog:** a folder with the hidden attribute was left out. Avalonia
    12.2.1's picker options have no way to ask for hidden items, so section 7's fallback, the Windows dialog shown
    directly, was built the same day (section 12.22).
  - **Not run:** IME input and Narrator, which need someone at the machine to listen and to install an input
    method.

**Navigation** inside the WebView is cancelled for every address except the page's own. Link clicks arrive as
`linkActivated`, and the window's view model hands them to the right command (PRD NAV-3).

### 4.4 Live Preview

Live Preview is CodeMirror showing the session text, with decorations that hide syntax and draw blocks. The
decorations come from a **Live Preview map** that Markdig produces, so Live Preview shows exactly what Read mode shows
(PRD LIVE-6).

`ILivePreviewMapper.Map(MarkdownSource source, DocumentLocation location, SourceRange visibleRange)` returns a
`LivePreviewMap` for one text version, covering the visible range plus two screens either side:

| Entry | Holds | Page does |
|---|---|---|
| Inline style | Range and kind: heading level, bold, italic, strikethrough, highlight, inline code, link, wikilink, tag | Marks the range with the matching style |
| Hidden syntax | Ranges of markers such as `**`, `#`, `[`, `](url)`, `%%` | Hides them, except on lines the cursor or selection touches (PRD LIVE-1, LIVE-2) |
| Block | Range and rendered HTML for images, tables, math, Mermaid, front matter and note embeds | Replaces the range with a widget holding the HTML, drawn by `render.js`; shows the source when the cursor enters (PRD LIVE-3) |
| Task | Range of `[ ]` or `[x]` | Shows a checkbox; a click sends a one-character text change (PRD LIVE-4) |

The flow:

1. The page sends each change to the host (section 5.3).
2. After an 80 ms pause, the host maps the newest version on a background thread and sends the map with its version.
   When the cursor leaves a line whose changes the host has not mapped yet, the page sends its waiting batch at once,
   marked to map now, and the host maps it without the pause.
3. The page maps the entries forward through any changes made since that version, using CodeMirror's position
   mapping, and rebuilds its decorations. Widgets compare their HTML, so a new map leaves unchanged widgets in place.

The line being typed on shows raw syntax anyway, so a map that arrives a moment late is never visible there. A line
renders when the cursor leaves it, within about 100 ms on a 100 KB document. Spike 6 measured this, and Markdig drives
every entry.

**Spike 6 results** (2026-12-05). A throwaway Avalonia 12.2.1 window, built in Release, ran the measurements over the
real bridge: WebView2 runtime 158.0.4370.61, the pinned CodeMirror packages, and Markdig 1.6.0 with Markpad's
pipeline. A prototype mapper walked the syntax tree and wrote every entry kind in the table above as compact JSON. The
document was an invented 100 KB logbook of 2,906 lines with headings, inline styles, links, task lists, alerts,
tables, code, math, Mermaid and images. Each result held over three runs:

- **Markdig is fast enough.** Parsing the whole document takes 2.5 to 3 ms (median) in a quiet process, and 5 to 6 ms
  on a background thread while the window takes typing. Mapping the visible range plus two screens either side adds
  0.2 ms. A map holds about 620 entries in 22 KB of JSON. Rendering and sanitizing every block widget again costs 7 to
  8 ms, so the mapper caches block HTML by its source text. Read mode's whole render takes 25 to 29 ms, for
  comparison.
- **The bridge and the page add little.** `InvokeScript` delivers a map in about 1 ms, and the host's await returns
  after 3 ms. Mapping the entries forward, building the decorations and dispatching them takes 1 ms (median), and 6
  to 11 ms at the 95th percentile.
- **A line whose map is current renders at the next frame,** 15 ms after the cursor leaves it.
- **Without the flush in step 2, a line just typed on renders too late.** Typing a bold word at 60 ms a key and
  leaving at once, it rendered after 99 ms when an arrow key left the line, and after 151 to 164 ms when Enter did.
  The 50 ms batch and the 80 ms pause run one after the other, and Enter is a change of its own that starts both
  again. With the flush, the same tests render in 15 to 17 ms (median) and 30 ms at most. At 150 ms a key, the map is
  current before the cursor leaves, and the line renders within 21 ms either way.
- **No flicker.** While typing, with a map arriving after every pause, no other line's DOM changed, no widget was
  rebuilt, and the typed line did not move on screen. A screenshot showed every entry kind drawn as intended. The one
  visible change is on the typed line itself: a map made mid-word can style it briefly, so `**word*` shows in italics
  until the second `*`.
- **The first map is slow,** 270 to 510 ms, while the JIT compiles Markdig, the mapper and the sanitizer. Milestone 6
  warms the mapper on a background thread at startup. Garbage collection gives host parse times of up to 20 ms at the
  95th percentile.
- **Lezer is not needed.** For reference, CodeMirror's own parser takes 32 to 72 ms for the whole document on the
  page's thread, and 1 to 2 ms after a key. Building styles and hidden syntax from its tree for the visible range takes
  0.1 ms. Markdig meets the target, so the shared span test the fallback needed is not written.
- Started as `dotnet Spike6.dll` rather than as its own executable, Avalonia chose its WebView1 adapter, and the cast
  to `IWindowsWebView2PlatformHandle` failed. Markpad always starts as `Markpad.exe`.

**Editing commands** run in the page as CodeMirror commands: the formatting toolbar and right-click menu (PRD LIVE-7),
list continuation (PRD EDIT-7), table cell navigation (PRD LIVE-8), and Markdown typing shortcuts (PRD LIVE-9). Each is
a function from the editor state to a text change, so each changes only the characters it means to (PRD LIVE-5). The
Avalonia toolbar sends `command` messages that run the same functions.

Above `previewSizeThreshold` (1 MB), Live Preview is unavailable and the file opens in Source mode (PRD QUAL-2).

### 4.5 Images

Images are resolved, allowed and read by Markpad's C# code. The page never reads a folder; it receives the bytes of
the images the renderer listed and nothing else (PRD IMG-7).

**What the WebView offers** (from its source at tag 12.1.2, read 2026-12-04):

| Feature | In `Avalonia.Controls.WebView` 12.1.2 |
|---|---|
| Run script, receive page messages, cancel navigation | Yes |
| PDF (`PrintToPdfStreamAsync`) and the print dialog | Yes, on Windows |
| The underlying WebView2 object | Yes: `TryGetPlatformHandle()` gives the native `CoreWebView2` pointer |
| Answer a resource request with bytes | No: `WebResourceRequested` can read and change headers, but cannot respond |
| Map a host name to a folder | No |
| Base address for an HTML string | Ignored on Windows |

**Resolution.** The renderer turns every image reference (PRD IMG-1, IMG-2) into an `ImageResource`:

- an opaque `ImageToken`, a hash of the resolved path and its last-write time, so a changed file gets a new token
  and the browser cache never shows a stale image (PRD IMG-5);
- the resolved path, or the remote address;
- the content type, from the file signature rather than the extension;
- a status: found, remote, missing, or blocked.

In the HTML, a local image becomes `<img src="https://resource.markpad/<token>/<file name>" loading="lazy">`. A
missing one becomes a placeholder element naming the path (PRD IMG-4). Remote images keep their address, subject to
`allowRemoteImages`. Each address in a `srcset` resolves the same way, but one that is missing or blocked is dropped
from the list rather than shown as a placeholder (section 12.36).
`IImageReader.OpenAsync(ImageToken token, CancellationToken cancellationToken)` returns the
bytes for a token from the current or the previous render, and refuses every other token. Live Preview image widgets
use the same addresses.

The window's watcher (section 5.5) also watches the files of the images in the current render. A change re-renders
the document, which issues a new token for the changed image only.

**Delivery to the page.** The Application hides the route behind one interface, `IPageResourceChannel`, chosen once at
startup:

- **Route A, chosen for Windows: request interception on the native object.** The Application takes the
  `CoreWebView2` pointer from `TryGetPlatformHandle()`, wraps it with the Microsoft.Web.WebView2 package, and
  registers a `WebResourceRequested` filter for `https://resource.markpad/*` and `https://app.markpad/*`. The handler
  answers each request with a stream from `IImageReader` or from the embedded assets. Images stream directly, the
  browser caches them, and `loading="lazy"` meets PRD IMG-8. Spike 1 confirmed it works; the results follow this
  list.
- **Route B, guaranteed: the message bridge.** The page loads from `file://` in the install folder. The page watches
  images as they scroll into view, sends `imageRequested` with the token, receives the bytes in chunks, and sets the
  element's source to a `blob:` address. This uses only features confirmed above, works on every engine Avalonia's
  WebView supports, and is the default for a later macOS build. The Content-Security-Policy allows images
  only from `blob:` and `data:` (and `https:` when remote images are on), so the `file://` page cannot load a file by
  itself.

Milestone 2 builds route A only, as `WebView2ResourceChannel`, with the routing in `PageResourceServer` where tests
reach it. `IPageResourceChannel` arrives with route B, when there are two routes to choose between.

Linux takes route A's shape on WebKitGTK rather than route B (2026-12-08, section 12.11): the page is served
through a `markpad:` scheme registered on the WebView's WebKit context, answered by the same `PageResourceServer`.

**Spike 1 results** (2026-12-04). A throwaway Avalonia 12.2.1 app, built in Release, with `Avalonia.Controls.WebView`
12.1.2 and Microsoft.Web.WebView2 1.0.4370.26. WebView2 runtime 158.0.4370.45, Windows 11, a 1200 by 900 window. The
test images were generated noise: one 11 MB PNG of 5200 by 3400 pixels, and 200 PNGs of about 180 KB each.

- **Route A works.** `AdapterCreated` gives an `IWindowsWebView2PlatformHandle`.
  `CoreWebView2.CreateFromComICoreWebView2` wraps its `CoreWebView2` pointer in 7 to 11 ms. The handler served the
  page and every image from a `FileStream`. Avalonia's own `WebResourceRequested` event kept firing for the same
  requests, so the two handlers live side by side.
- The window needs an application manifest that lists Windows 10 and later as supported. Without one, Avalonia
  cannot create the native child window and the app stops at startup. Avalonia's project templates include one.
- The Application wraps the pointer again on every `AdapterCreated`. The spike did not check whether moving the
  control in the visual tree creates a new adapter, and wrapping on every event covers that case.

| Measured from the page | Route A | Route B, 1 MB chunks |
|---|---|---|
| 11 MB image, request to painted | 300 to 531 ms (6 runs) | 833 to 928 ms (3 runs) |
| First view, 200 images | 66 to 158 ms; 4 or 5 images fetched | 109 to 128 ms; 3 images fetched |
| First view, the first 2 images only | 70 to 149 ms | 89 to 118 ms |
| First view, no images | 66 to 110 ms | 61 to 75 ms |

Both routes meet PRD IMG-8. The 200-image page shows its first view as fast as the same page with only its first 2
images, because neither route fetches an image until it nears the screen. Route B meets the 1-second rule with little
margin, and only with large chunks: 4 MB chunks took 717 to 759 ms, and 256 KB chunks took 1.3 to 3.8 seconds. It
also sends a third more bytes than the file, as base64 through script calls from the UI thread. Route A is used on
Windows, and its WebKitGTK form on Linux. Route B stays the design for a later macOS build, and is measured again
on that engine.

Routes considered and rejected:

- Mapping a folder to a host name: it cannot reach images outside the folder, such as `../shared/logo.png` or a
  vault's attachment folder, and it exposes the whole folder to the page.
- Giving the page `file://` access to the user's folders: it exposes every file a document can name.
- `data:` URLs in each render: they resend every image on every keystroke.

**Pasting and dropping images** (PRD IMG-9). The page sends the image bytes, or the dropped file's path, with
`imageInserted`. `Orchestrator.Workspace` finds the attachment folder (the vault's setting, from `Adapter.Markdown`,
or the `attachmentFolder` setting), writes the file through `Adapter.Documents` under a name that cannot collide, and
returns the relative link. The host sends it to the page as a text change at the cursor. The toolbar's Image button,
and Image in the right-click menu, which asks the host with `pickImage`, open a file dialog that starts in the
document's folder and offers the image types attachments take (added 2026-12-06). A dropped or picked file is linked
where it is, not saved (PRD IMG-11, section 12.9).

**Pasting formatted text** (added 2026-12-06). A paste that carries HTML, as a copy from a web page, Word, Google
Docs or Read mode does, goes to the host with `paste`, and `Adapter.Markdown`'s `IHtmlConverter` writes it as
Markdown: headings, bold, italic, strikethrough, links, lists and task lists, quotes, code, tables, images, and
KaTeX math from its TeX annotation. It parses the HTML with AngleSharp (from HtmlSanitizer), first undoing Word's
list paragraphs and Google Docs' wrapping `<b>`, as Quill's clipboard module does (section 13). An image written into
the HTML as a `data:` address keeps only its alt text. HTML with no formatting, such as a code editor's copy, gives
no Markdown, and the paste's plain text goes in instead. One paragraph goes in at the cursor; anything else goes on
lines of its own with a blank line around it, so a pasted table or list does not take in the line after it.
Ctrl+Shift+V pastes the plain text, and so does a paste into code.

**Pivot point.** If spike 1 shows route A does not work, and route B cannot display a 10 MB image within 1 second
(PRD IMG-8), Markpad stops using `Avalonia.Controls.WebView` on Windows. It then hosts WebView2 directly in an
Avalonia `NativeControlHost`, through the Microsoft.Web.WebView2 package, which exposes every WebView2 feature. The
page, CodeMirror, and every project except the Application are unchanged; the cost is a browser host per platform
when macOS and Linux arrive. Spike 1 showed both routes work, so Markpad keeps `Avalonia.Controls.WebView`.

### 4.6 Messages between host and page

Messages are JSON with a `type` field. The C# records are the single definition: a unit test exports their JSON
schema with `System.Text.Json`'s schema exporter and fails if `src/web/bridge.schema.json` differs, and the web build
generates its TypeScript types from that file. The page sends with the `invokeCSharpAction` function the WebView
injects, and the host receives on `WebMessageReceived`. Version 12.1.2 has no host-to-page message call, so the host
sends by calling one function in `document.js` through `InvokeScript`.

Every message except `ready` and `shortcut` carries a `TabId`. A shortcut is an app command, such as Open, that acts
on the window rather than on a tab.

Milestone 2 has no schema yet. The schema test and `bridge.schema.json` arrive in milestone 5, with the generator
(section 13). Until then the Read-mode messages (`ready`, `rendered`, `reveal`, `visibleRange`, `linkActivated`,
`shortcut`) are written twice by hand: as C# records in `Bridge/` and as TypeScript types in `bridge.ts`. The host
writes each script with `Utf8JsonWriter`, which escapes `<`, `>`, quotes, U+2028 and U+2029, so document text cannot
end the call and run as script; a unit test feeds it hostile text. `PageMessageReader` drops any message that is
malformed or of a type the host does not take.

| Direction | Type | Payload |
|---|---|---|
| Page to host | `ready` | none |
| Host to page | `load` | text (in chunks for large files), version, mode, cursor and scroll position, settings the page needs |
| Host to page | `selectTab` / `closeTab` | which tab |
| Page to host | `tabNeeded` | a restored tab selected for the first time (PRD SESS-6) |
| Page to host | `viewState` | cursor, selection and scroll position, after each pause (kept in the session, PRD SESS-1) |
| Page to host | `changes` | base version, new version, changes (from, to, inserted text) |
| Page to host | `checksum` | version, hash of the page's text |
| Host to page | `resync` | full text and version, after a checksum mismatch |
| Host to page | `rendered` | version, body HTML |
| Host to page | `reveal` | source offset to scroll to (an outline heading) |
| Host to page | `livePreviewMap` | version, entries (section 4.4) |
| Page to host | `visibleRange` | from, to |
| Page to host | `mapNow` | which tab: the cursor left a line the newest map does not cover (section 4.4) |
| Page to host | `block` | which tab, the cursor line's heading level (0 for none) and the formats the cursor is in, when either changes |
| Host to page | `flush` / page to host `flushed` | version (before every save) |
| Host to page | `command` | command name (formatting, mode) |
| Host to page | `insertText` | text, at the cursor; whether it is Markdown blocks, which go on lines of their own |
| Page to host | `shortcut` | command name |
| Page to host | `selection` | which tab, the cursor's line and column, the words in the document and in the selection (none when nothing is selected), for the status bar |
| Page to host | `linkActivated` | href or wikilink target |
| Page to host | `imageRequested` / host to page `imageDelivered` | token; content type and bytes in chunks (route B only) |
| Page to host | `imageInserted` | a dropped file's name, or none when pasted; the bytes as base64 |
| Page to host | `paste` | which tab, the paste's HTML and plain text (section 4.5) |
| Page to host | `pickImage` | which tab: the user chose Image in the right-click menu, for the host's file dialog |
| Page to host | `diagramFailed` | source position, message |

## 5. Documents

### 5.1 Reading

`IDocumentStore.ReadAsync(DocumentPath path, CancellationToken cancellationToken)` returns a `ReadOutcome`: either a
`LoadedDocument`, or a refusal that names the reason. A refusal is an expected outcome, not an exception. Before
reading any bytes:

1. **Resolve the real file.** A path reached through a junction or a symbolic link, at any level, is resolved to its
   final target, which is what Markpad reads, saves and watches (PRD OPEN-13). The tab keeps showing the path the user
   opened.
2. **Check the size.** A file over 10 MB is refused with `FileTooLarge`, carrying the size, before anything is read
   (PRD OPEN-10).
3. **Check that it is text.** The first 8 KB are inspected. Zero bytes, outside a UTF-16 byte-order mark or a UTF-16
   pattern, mean the file is refused with `NotText` (PRD OPEN-11).

Nothing treats a file or folder differently because its name begins with a period or it is marked hidden
(PRD OPEN-12).

A `LoadedDocument` holds the text with every line ending as `\n`, a `TextFormat`, and a `ContentHash` of the bytes on
disk.

`TextFormat` records everything needed to write the same bytes back:

| Member | Values |
|---|---|
| `Encoding` | UTF-8, UTF-16 LE, UTF-16 BE, or a Windows code page |
| `ByteOrderMark` | present or absent |
| `LineEndings` | the ending of every line (LF, CRLF or CR), stored compactly as runs; its most common ending is shown in the status bar |

Detection (PRD OPEN-8):

1. A byte-order mark decides.
2. Without one, strict UTF-8 decoding, which fails on any invalid byte, decides.
3. If that fails, the Windows ANSI code page decodes the file. The document opens normally if re-encoding the text
   reproduces the original bytes exactly, and read-only with a message if it does not (PRD OPEN-9).

**Why the text is normalized and the endings are kept apart.** CodeMirror joins lines with one separator and counts a
line break as one position. The session text therefore uses `\n` throughout, which keeps CodeMirror positions and
Markdig spans identical (section 4.1). Each line's original ending is kept in `LineEndings`, so a mixed file stays
mixed, an unedited file re-encodes to its original bytes, and an edited file differs only on the lines that were
edited (PRD SAVE-2, LIVE-5).

### 5.2 Saving

`IDocumentStore.SaveAsync(DocumentPath path, SessionText text, TextFormat format, CancellationToken cancellationToken)`:

1. Rejoin the lines with their endings from `LineEndings`, and encode with the format, adding the byte-order mark if
   the format says so.
2. Write to `.<name>.markpad-save` in the real file's folder (section 5.1, step 1), and flush to disk.
3. `File.Replace` the real file with the temporary file, which keeps its attributes and permissions. The junction or
   link the user opened it through is never replaced, so it still points at the saved file (PRD OPEN-13). When the
   file does not exist (Save As), move the temporary file into place.
4. Record the hash of the bytes written, which the watcher uses to recognize Markpad's own save (PRD SAVE-6).

Any failure deletes the temporary file and reports a `SaveOutcome` that names the reason; the original is untouched
(PRD SAVE-1). Saves for one document are queued, never concurrent. Before each save the host sends `flush` and waits
for `flushed`, so the last keystrokes are included. If the page doesn't answer within one second, the host saves what
it has and logs it. Quitting awaits every queued save before the process exits (PRD SAVE-4), which is MarkEdit's
freeze-and-loss lesson.

**Spike 3 (2026-12-04): `File.Replace` is safe in a synced folder and through a junction.** In a OneDrive folder with
Files On-Demand, it replaced a downloaded file, an online-only file, and the same file five times 200 ms apart, each
in 4 to 20 ms. After 75 seconds OneDrive showed no conflict copies, every file held the last text, and the online-only
file had gone back to online-only. Saving through a junction, or to its resolved path, left the junction in place. A
symbolic link to a single file needs Developer Mode or administrator rights to create, so it was not tried; the store
resolves the real path before writing, so the link itself is never replaced. No fallback is needed.

### 5.3 The document session

`Orchestrator.Workspace` keeps one `DocumentSession` per tab: the session text, its `LineEndings`, a version number,
the text last loaded or saved, the tab's mode, and its cursor and scroll position. An untitled tab has a session with
no path. The page holds the editor's copy; the session holds the authoritative one.

- **Changes.** The page sends changes at most every 50 ms, and at once before a save or, in Live Preview, when the
  cursor leaves a line it changed (section 4.4). Each carries the version it applies to. `Adapter.Documents` applies a
  change set to the text and its `LineEndings` together: lines a change does not touch keep their endings, and new
  lines take the file's most common ending. A change for the wrong version
  asks the page for a `resync`.
- **Checksums.** After each pause in typing, the page sends a hash of its text. A mismatch means the copies drifted,
  which should never happen. The host logs it and takes the page's full text, so the session matches what the user
  sees.
- **If the page crashes.** The WebView raises `ProcessTerminated`. The host reloads the page from the session, so at
  most the last 50 ms of typing is lost. Each tab's state is rebuilt from its session; undo history before the crash
  is gone.
- **Modified state** (PRD SAVE-3). A document is modified when the session text or its line endings differ from
  those last loaded or saved. Lengths are compared first; the full text only when lengths match. Undo lives in the
  page (CodeMirror's history), and undoing back to the saved text clears the mark because the texts match again.

### 5.4 Attachments

`IAttachmentWriter.WriteAsync(AttachmentFolder folder, AttachmentName name, Stream content, CancellationToken
cancellationToken)` in `Adapter.Documents` writes a pasted or dropped image atomically. A name that already exists
gets a numeric suffix, and the written path is returned. Pasted images are encoded as PNG in the page before they are
sent (PRD IMG-9).

### 5.5 External changes

`IDocumentWatcher` watches each open file's real folder (section 5.1, step 1) for that file name, with a 500 ms
debounce. On a change it reads the file, hashes it, and reports a `DiskChange` only if the hash differs from both the
last loaded and the last saved hash. Timestamp-only touches by sync tools and Markpad's own saves are therefore silent
(PRD SAVE-6). A file that has grown past 10 MB is reported as `TooLargeToReload` without being read (PRD OPEN-10).

`Orchestrator.Workspace` decides what a change means:

| Document | Disk | Result |
|---|---|---|
| Unmodified | Changed | Reload silently: the page receives the new text as one change, keeping the cursor and scroll position (PRD SAVE-5) |
| Modified | Changed | Show the bar: Reload, or Keep Mine (PRD SAVE-5) |
| Any | Grown past 10 MB | Keep the text; the bar says the file is now too large to reload (PRD OPEN-10) |
| Any | Deleted or renamed | Keep the text and mark the file as missing; Save becomes Save As (PRD SAVE-8) |

The same table applies when a session is restored (section 5.6): each restored tab with a path is compared with its
file on disk before it is shown (PRD SESS-5).

### 5.6 The session store

The session store is how Markpad keeps every tab across quits, crashes and Windows restarts (PRD SESS-1 to SESS-9).
It lives in `%LOCALAPPDATA%\Markpad\Session\`, which Windows does not roam or sync (PRD SESS-7), and belongs to
`Adapter.Documents` behind `ISessionStore`.

| File | Holds | Written |
|---|---|---|
| `session.json` | The tab order, the selected tab, and for each tab: its `TabId`, path (or none), mode, cursor and scroll position, the hash of the file as last loaded or saved, the encoding the user reopened it in (or none), and whether it has unsaved text | When tabs open, close, move or change mode, and with each text write |
| `tabs/<TabId>.json` | A tab's unsaved text, its line endings and its `TextFormat` | Within 2 seconds of the last change to a modified or untitled tab (PRD SESS-2) |

- **Writing.** Every write is atomic (temporary file, then replace), so a crash mid-write leaves the previous
  version. Writes are queued per tab and never block typing. A tab with no unsaved text has no `tabs/` file: its text
  is the file on disk. Saving a tab deletes its `tabs/` file. Closing a tab, with Don't Save or after saving, deletes
  it too. A `tabs/` file with no entry in `session.json` is removed at startup. The 2-second timer runs on the
  injected `TimeProvider`.
- **Quitting** (PRD SAVE-4, SESS-1). Markpad flushes every pending write, writes `session.json` last, and exits
  without asking. Windows' end-of-session notice triggers the same flush, so a restart or sign-out behaves like a
  quit.
- **Restoring** (PRD SESS-1, SESS-5, SESS-6). At startup `Orchestrator.Workspace` reads `session.json` and recreates
  the tab strip. Only the selected tab's text is read at startup, from its `tabs/` file or from disk. Each other tab is
  read when first selected. A restored tab with a path goes through the external-change table in section 5.5. Until
  it is read, a tab counts as modified when `session.json` says it had unsaved text, so it shows its dot, and
  closing it, or quitting with restore turned off, reads its text and asks about saving as for any other tab.
- **Turning it off** (PRD SESS-8). With `restoreSession` false, the store is not written. Quitting then asks about
  each tab with unsaved changes, and nothing comes back at the next start.
- **Restart after a Windows restart** (PRD SESS-9). `Adapter.Shell` registers Markpad with Windows' application
  restart service, with no arguments, so Windows starts it again and it restores its session.

The store holds text the user may never have saved anywhere else. It is never logged, never included in a
diagnostic, and its location is written in `README.md`.

## 6. Shell integration (Windows)

`Adapter.Shell` writes only under `HKEY_CURRENT_USER`, so no administrator rights are needed (PRD OPEN-2):

- `Software\Classes\Markpad.Markdown` and `Software\Classes\Markpad.Text`: a friendly name, an icon, and
  `shell\open\command` = `"<exe>" "%1"`.
- `Software\Classes\.md\OpenWithProgids`, and the same for `.markdown`, `.mdown` and `.mkd`: a `Markpad.Markdown` value.
  `.txt\OpenWithProgids` and `.log\OpenWithProgids`: a `Markpad.Text` value (PRD OPEN-2).
- `Software\Markpad\Capabilities\FileAssociations` plus `Software\RegisteredApplications\Markpad`, so Markpad is
  listed in Windows' Default apps.

After writing, it calls `SHChangeNotify` so Explorer picks the change up. The "Make Markpad the default" command
opens the Default apps settings page for Markpad (PRD OPEN-3). Windows protects the user's default choice, so Markpad
never writes it.

Registration runs from the installer's install hook and again from a menu command; unregistration runs from the
uninstall hook. Milestone 8 built the menu command and milestone 9 the hooks (sections 12.8 and 12.10). The instance
pipe is named per Windows user session, and only accepts a file path from the same user. At startup, `Adapter.Shell` also registers with Windows' application restart service (`RegisterApplicationRestart`)
for PRD SESS-9.

The File > Open dialog shows hidden items, so folders such as `.claude` and `.github` are visible even when they
carry the hidden attribute (PRD OPEN-12). Avalonia's storage provider cannot ask for that, as spike 2 found, so on
Windows `Adapter.Shell` shows the Windows dialog itself (`IOpenDialog`, section 12.22). Insert image, Save As, the
exports and saving a diagram do the same (`IOpenDialog` and `ISaveDialog`, section 12.24).

This is the one project with Windows-only code, marked `[SupportedOSPlatform("windows")]`. The Linux build leaves
it out (section 12.11); a later phase may add a Linux or macOS implementation of the same contracts. On macOS, a
document arrives as an Apple "open file" event rather than a command-line argument, which the Application's startup
will need to accept as a second route.

## 7. Settings

`settings.json` lives in `%APPDATA%\Markpad\`, with a JSON schema shipped beside the app and referenced from the file.
App state (recent files, the outline's layout and the zoom level; window positions later) lives separately in
`%LOCALAPPDATA%\Markpad\state.json`, so the user's settings file never changes on its own. Section 12.8 records how
both files are read and written.

Validation is per key (PRD UI-3):

- A missing, wrong-typed or out-of-range value falls back to its default.
- The ignored key and the reason are reported in a dismissible bar.
- A file that is not valid JSON is never overwritten: Markpad runs on defaults and says so.

Phase 1 settings: `openMode`, `newTabMode`, `newFileEncoding` and `newFileLineEnding` (section 12.46),
`restoreSession`, `theme`, `allowRemoteImages`, `attachmentFolder`,
`editorFontFamily`, `editorFontSize`, `lineNumbers`, `wordWrap`, `previewSizeThreshold`, `checkForUpdates` (section
12.10), `pdfPaper` and `pdfMargins` (section 12.21). `sourceSideView` was removed with the side view (section 12.13),
and `autosave` when autosave was dropped (section 12.15). The 10 MB file limit is not a setting. Each maps to a member
of one options type per consumer.

## 8. Application layer

- **MVVM.** The window and each tab are views with view models. View models are framework-bound behavior classes
  (`code-software-standards` section 4.1): state the view reads has a private setter, and commands call contracts.
  A view model that starts deciding something, such as reload versus prompt, has found an Orchestrator method.
  CommunityToolkit.Mvvm 8.4.2 (MIT) generates the properties and commands. Its `[ObservableProperty]` partial
  properties are the case the house ruling on partial properties allows: a named source generator requires them.
- **Views.** `MainWindow` hosts the `TabStrip`, the `Toolbar`, `DocumentView` (the WebView and the page bridge),
  `OutlineView`, `StatusBar` and `NoticeBar` (for external changes, files too large or not text, and settings errors).
  The tab strip is Avalonia's; the editor states behind it live in the page. Avalonia's compiled bindings are on
  everywhere.
- **Title bar.** The window extends its content into the title bar and draws its own: the toolbar, the document's
  name and the minimize, maximize and close buttons share one strip in the window's chrome color (Matt,
  2026-12-04). Avalonia's `WindowDecorationProperties.ElementRole` marks the strip as the title bar and each button
  by its role, so Windows still handles dragging, double-click to maximize, Snap and the Windows 11 snap layouts.
  The window's menu sits at the strip's left, behind the Global Navigation glyph, and holds what is not about one
  document: Open, Settings and Make Markpad the default app. The button beside it hides the outline and shows it
  again at the width the splitter left it, and `state.json` keeps both for the next start (section 12.8).
  The selected tab carries a chevron for the document's menu: Save, Save as, Export and Close. A tab's close button
  shows only while the pointer is over the tab, and keeps its space so tabs do not move. Untitled tabs are numbered
  from the second, each taking the lowest number no other untitled tab shows, so a restored session may renumber
  them. A tab dragged along the strip follows the pointer and keeps its new place in the session (Matt,
  2026-12-05). The buttons draw Fluent UI System Icons as paths, so every system shows the same icons
  (2026-12-08, section 12.11).
- **The bridge.** `DocumentView` owns the WebView, the `IPageResourceChannel`, and the translation between bridge
  messages and calls to `Orchestrator.Workspace` and `Adapter.Markdown`. It decides nothing about the document.
- **Startup.** `Program` is a documented class with a documented `Main`; the house standards rule out top-level
  statements. Inside the namespace `Markpad.Application.Desktop`, the name `Application` means that namespace, so
  `App` derives from `Avalonia.Application` written in full.
- **Generated code and the analyzers.** Spike 5 (2026-12-04) built a small Avalonia 12.2.1 app with
  CommunityToolkit.Mvvm 8.4.2 under copies of the house `Directory.Build.props` and `.editorconfig`. The app had
  compiled bindings, a named control, two `[ObservableProperty]` partial properties and a `[RelayCommand]`. It built
  with no warnings and no errors, and it ran. A `TODO` and a missing `this.` planted in hand-written files failed the
  build, so the analyzers were running.
  - Both generators begin every file with `// <auto-generated/>`, and the analyzers skip such files. The XAML
    compiles to IL after the C# build, where no analyzer looks. Nothing needs excluding, and Signalbox needs no
    change.
  - One gap: the generated half of an `[ObservableProperty]` carries `/// <inheritdoc/>`, so the build accepts a
    hand-written half with no summary. Review checks it.
- **Logging.** `Microsoft.Extensions.Logging` writes to rolling files in `%LOCALAPPDATA%\Markpad\Logs`. Log entries
  never include document text, and nothing is sent anywhere (PRD QUAL-4). Section 12.12 records how it was built.

## 9. Testing

C# tests are MSTest, written as the `code-csharp-mstest` skill describes. TypeScript tests use Vitest. All sample
documents are invented for the repository, and one fixture folder serves both languages.

| Area | Project | How |
|---|---|---|
| Rendering | Unit | Golden files: `Fixtures/Rendering/<name>.md` beside `<name>.html`. One fixture per GitHub feature and per Obsidian extension, including edge cases such as a wikilink inside code, nested callouts and an unterminated `%%`. |
| Live Preview maps | Unit | Golden files: the same fixtures beside `<name>.livepreview.json`, listing every entry with its range. Asserts that every block in the rendered HTML has a matching block entry (PRD LIVE-6). |
| Sanitizing | Unit | Hostile fixtures (script tags, `javascript:` links, event attributes, `<iframe>`); the output must contain none of them. |
| Link resolution | Unit | A fake file system builds vaults with duplicate names, nested folders, and no `.obsidian` folder; notes under `.github/skills` and `.claude/skills` that link to each other and resolve (PRD OPEN-12); and a link loop that the index visits once. |
| Opening checks | Unit | A file of exactly 10 MB opens and one byte more is refused before any read; binary fixtures are refused as not text; UTF-16 files without a byte-order mark are not mistaken for binary (PRD OPEN-10, OPEN-11). |
| Image resolution | Unit | Fixtures for every reference form in PRD IMG-1: relative, `..`, absolute, `file:///`, spaces, percent-encoding, HTML `<img>`, Obsidian embeds with sizes, missing files. Tokens change when a file's last-write time changes, and `IImageReader` refuses a token not in the current or previous render. |
| Round trip | Unit | Byte fixtures for UTF-8 with and without a byte-order mark, UTF-16 LE and BE, a Windows-1252 file, LF, CRLF, CR, mixed endings, no final newline, trailing spaces and non-breaking spaces. Read then save must equal the original bytes (PRD goal 5). |
| Edit sessions | Unit | Scripted change sets applied to each round-trip fixture, then saved. The saved bytes differ from the original only on the edited lines, and the untouched lines keep their endings (PRD LIVE-5). |
| Document sessions, modified state, external-change decisions, attachments | Unit | Orchestrator tests with fake adapters and `FakeTimeProvider`, including version mismatches, checksum mismatches and a page crash. |
| Session store and restore | Unit | Saved, modified and untitled tabs in both modes are written and restored with text, order, selection, cursor and scroll; text reaches the store within 2 seconds; saving or closing a tab removes its text file; orphaned files are removed; restore applies the external-change table; only the selected tab is read at startup; with `restoreSession` off, nothing is written (PRD SESS-1 to SESS-8). |
| HTML export | Unit | Both forms from fixture documents with images in the document folder, a sibling folder and a vault attachment folder. Asserts every image is embedded or copied, links point at the copies, two same-named images do not collide, and no UI assembly is referenced (PRD EXP-1 to EXP-3). |
| Settings | Unit | Per-key fallback, unknown keys, broken JSON left untouched. |
| Bridge contract | Unit | The exported schema equals `bridge.schema.json`. |
| Architecture | Unit | Project references and public types, as in section 2. |
| Editor commands, decorations, change batching | Vitest | Each formatting command on fixture text produces the expected text change and nothing else (PRD LIVE-5, LIVE-7). Decorations built from a map hide syntax off the cursor line and show it on it. Positions map correctly through changes made after the map's version. |
| Atomic save, watcher, session store | Integration | A real temporary folder. Covers a failed save leaving the original intact, a self-save raising no change, a timestamp-only touch raising no change, and a session write interrupted midway leaving the previous version readable. |
| Junctions and links | Integration | A file opened through a directory junction and through a file symbolic link, in a folder whose name begins with a period. Saving writes the real file, the junction and the link still exist and point at it, and the watcher reports changes made through either path (PRD OPEN-12, OPEN-13). |
| Whole app | Manual checklist | Double-click from Explorer, the default-apps flow, Live Preview editing by someone new to Markdown (PRD release criteria), Narrator in every mode, IME input, printing and PDF, a OneDrive-synced folder, a 10 MB file and a larger one, ending the process with unsaved tabs open and restarting Windows, and editing a `SKILL.md` under `.claude/skills` reached through a junction. Kept in `docs/CHECKLIST.md`, with installing and uninstalling. |

## 10. Risks and spikes

Each spike is a short, throwaway check, done before the milestone that depends on it. Its code is not kept; its result
is recorded in the section it answers. Spike 1 is done: route A, section 4.5. Spike 4 is done: section 3.1. Spike 5
is done: section 8. Spike 3 is done: section 5.2. Spike 6 is done: section 4.4. Spike 2's measured half is done,
section 4.3; its checks by hand ran on 2026-12-11 (section 4.3), all but IME and Narrator.

| # | Question | If the answer is no |
|---|---|---|
| 1 | Images, route A: does the Microsoft.Web.WebView2 package wrap the `CoreWebView2` pointer from `TryGetPlatformHandle()`, and can its `WebResourceRequested` answer requests alongside the Avalonia control? Route B: does the message bridge show a 10 MB image within 1 second, and 200 images without slowing the first view? | Route A fails: use route B. Both fail: take the pivot in section 4.5 and host WebView2 directly. |
| 2 | CodeMirror in Avalonia's WebView: does a 10 MB document load in under 1 second? Does switching between 50 tabs' editor states stay instant, and how much memory do they take? Do change batches keep up with fast typing? Do Ctrl+S and the other app shortcuts reach the host? Does focus move cleanly between the Avalonia tab strip and the page? Do IME input and Narrator work? Does the File > Open dialog show hidden folders? | Load large files in chunks; drop the editor state of tabs not used for a while and rebuild it from the session (losing their undo); fix focus with explicit focus calls; for IME or Narrator gaps, check CodeMirror's own issues and the WebView2 accessibility settings before going further; show the Windows dialog directly for hidden folders. |
| 3 | Does `File.Replace` work in a OneDrive-synced folder with Files On-Demand, and on a file reached through a junction, without breaking sync or the junction? | Write in place after copying the original into the session store. |
| 4 | Does WebView2 start fast enough for the 2-second target with ReadyToRun, and the 1-second plain-text target (PRD QUAL-6)? | Keep one WebView2 environment warm in the running instance. Show a plain-text tab in a native text box until the page is ready. |
| 5 | Do the house analyzers pass on Avalonia's generated code (XAML compiled code, MVVM source generators)? | Exclude generated files from analysis in the house `.editorconfig`, decided in Signalbox first. |
| 6 | Live Preview driven by Markdig maps: does a line render within 100 ms of the cursor leaving it on a 100 KB document, with no flicker while typing? | Move inline styles and hidden syntax into the page using Lezer; Markdig keeps blocks; add the shared span test (section 4.4). |

## 11. Accessibility

Accessibility is a requirement in every mode (PRD QUAL-3):

- CodeMirror's editing surface is a content-editable element, which Narrator reads as text.
- Live Preview widgets carry ARIA labels: an image's alt text, a checkbox's state, a diagram's title or "diagram".
- Hidden syntax is hidden from the screen as well as the eye. Narrator reads "Heading level 2, Plans", not "hash hash
  Plans", away from the cursor line.
- The Avalonia toolbar, outline and status bar use Avalonia's automation peers.

Spike 2 checks Narrator against all of this before Live Preview work starts.

## 12. Milestones

Each milestone leaves the tree building with green tests, and creates only the projects it needs.

1. **Solution and rendering core.**
   - Create `src/Markpad.slnx`, `Markpad.Adapter.Markdown` and `Markpad.Test.Unit`.
   - Build the GitHub pipeline, sanitizing and golden tests.
   - Record the solution and project names, and pinned versions, in `CLAUDE.md` and `README.md`.
2. **Read mode with images.**
   - Spike 1 runs first and settles the image route, or the pivot, before any other page work.
   - Then spikes 4 and 5.
   - Create `src/web/` with the render package and a page that has only Read mode.
   - Build `Markpad.Application.Desktop` with a read-only window: images, outline, links, themes.
3. **Documents.**
   - Create `Markpad.Adapter.Documents` and `Markpad.Orchestrator.Workspace`.
   - The size limit and text check, real-path resolution, encoding and line-ending round trip, change sets, atomic
     save, watcher, and the session store. Spike 3 runs first.
   - Create `Markpad.Test.Integration`.
4. **HTML export.** Create `Markpad.Orchestrator.Export` with both forms, with no UI dependency.
5. **Editing, tabs and sessions.** Spike 2 runs first. CodeMirror in Source and plain-text modes, one editor state per
   tab, the tab strip, the session bridge with checksums and resync, save, session restore end to end, the side view
   with scroll sync, find and replace, go to line, keyboard routing.
6. **Live Preview.** Spike 6 runs first. Live Preview maps, decorations, block widgets, checkboxes, the formatting
   toolbar and menu, table editing, pasting and dropping images.
7. **Obsidian extensions.** Wikilinks, embeds, callouts, highlights, comments, tags, link resolution, each in all
   three parts: parser, HTML, and Live Preview entries.
8. **Shell and settings.** Create `Markpad.Adapter.Shell` and `Markpad.Adapter.Settings`: registration for `.md`,
   `.markdown`, `.txt` and `.log`, restart registration, the single-instance pipe, the settings file and window.
9. **PDF and packaging.** Printing, PDF, and the installer. Run the manual checklist on a clean machine.

### 12.1 Milestone 2 as built

Milestone 2 (2026-12-04) opens one document at a time, from the command line, Ctrl+O or the Open button, and shows
it in Read mode with its outline. Links to Markdown files open in the same window; web and file links ask first. The
page follows Windows' light or dark theme. Where it differs from the sections above:

- **One document, no tabs.** `DocumentLoader` reads the file and renders it on a background thread. It stands in for
  `Orchestrator.Workspace` and goes when milestone 3 creates that project. It has no 10 MB limit or text check yet.
- **Route A only**, with no `IPageResourceChannel` (section 4.5).
- **No bridge schema**, and a new `reveal` message (section 4.6).
- **Find in Read mode (PRD NAV-2) waits for milestone 5**, with the page's keymap.
- **The Application targets `net10.0`**, not `net10.0-windows`. Only `WebView2ResourceChannel` is Windows code, and
  it is marked `[SupportedOSPlatform("windows")]`. The WebView2 package's WPF and WinForms assemblies are removed
  from the build: they bring in WPF, which clashes with Avalonia.
- **WebView2 keeps its profile** in `%LOCALAPPDATA%\Markpad\WebView2`. When the page's process ends, the view reloads
  the page and shows the last document again.
- The page is checked against a running window through WebView2's DevTools port: images and the placeholder,
  KaTeX, highlight.js, Mermaid, callouts, tables, task lists, front matter, anchor and document links, outline
  reveal and the dark theme, with no Content-Security-Policy errors. The Avalonia side (the outline panel, the
  notice bar and the two dialogs) still needs a check by hand.

### 12.2 Milestone 3 as built

Milestone 3 (2026-12-05) adds `Markpad.Adapter.Documents`, `Markpad.Orchestrator.Workspace` and
`Markpad.Test.Integration`. The Read-mode window now opens files through the workspace, so it has the 10 MB limit,
the text check, encoding detection and real-path resolution, and it follows changes on disk: an edit by another
program re-renders the document, and a deleted file shows a notice. Where it differs from the sections above:

- **The watcher reports, the workspace decides.** `IDocumentWatcher` reports every change after its debounce, with
  the file read and hashed, and keeps no hashes of its own. `Orchestrator.Workspace` compares the hash with the one
  last loaded or saved and the one last seen on disk (section 5.5), so the adapter holds no state that changes.
- **A file is UTF-16 without a byte-order mark** when at least a quarter of its first 8 KB are zero bytes and 90% of
  them fall on one side of each byte pair. A single stray zero byte in other text is refused as not text.
- **Unsaved text reaches the store within two seconds** because the first change starts a one-second timer that later
  changes join, rather than a timer that each change restarts: continuous typing is written every second.
- **The session store's writes return `Task<bool>`**, false when Windows refused the write and the previous version
  remains. A damaged or foreign store reads as an empty session, never an error.
- **`TabId` is a GUID** in `Adapter.Documents.Contracts`, as the store names files after it. The bridge's numeric tab
  identifier stays until milestone 5 brings tabs to the page.
- **Session restore is off in the app** (`WorkspaceOptions.RestoreSession` false) until milestone 5 brings tabs and
  editing; the workspace and its tests cover restore already.
- **Attachments (section 5.4) wait for milestone 6**, which is the first to paste or drop an image.
- **Integration tests use a junction, not a file symbolic link**, for the reason spike 3 gives. Unit tests cover a
  directory link on the fake file system.

### 12.3 Milestone 4 as built

Milestone 4 (2026-12-05) adds `Markpad.Orchestrator.Export` and an Export button in the window. The Save dialog's
file type picks the form: "Web page, single file" or "Web page, with a folder". Both forms of an invented note with
an image, math, code and a Mermaid diagram rendered the same in Edge, opened from disk with no network. Where it
differs from the sections above:

- **The render package builds two more scripts for exports**, `export/export-text.js` (KaTeX and highlight.js) and
  `export/export-diagrams.js` (Mermaid), plus `export/export.css`. Each script is one classic script with its dynamic
  imports inlined, because a browser refuses ES modules on a page opened from disk. An export carries the text script
  only when the document has math or code, and the diagram script only when it has a diagram. The diagram script is
  5.4 MB, so a single-file export with a diagram is about 6 MB.
- **Fonts are WOFF2 only, and only with math.** The style sheet's `@font-face` rules are removed from a document with
  no math; with math, each rule keeps its WOFF2 source, embedded as a `data:` address or copied to `fonts/`. The
  export build writes the fonts into the page build's `fonts/` folder under the same content-hashed names, so the
  assembly embeds each font once.
- **Images are rendered under `https://images.markpad.invalid/`** and each address is then replaced with a `data:`
  address or the copy's path. The renderer already blocks a document's own images on that host. An image shown twice
  is embedded or copied once; two images that share a name are copied as `name.png` and `name-2.png`.
- **The folder is named after the HTML file with `_files` added**, as browsers name a saved page's folder, and holds
  `images/`, `fonts/` and the scripts. The style sheet stays inside the HTML file in both forms.
- **Inline scripts are escaped** by writing the `<` of `</script`, `<script` and `<!--` as `\x3C`. In the bundles
  these appear only inside strings and regular expressions, where the escape means the same character.
- **`Adapter.Documents` gains `IFileWriter`**, the atomic write saving uses, for files that are not documents. It
  creates the parent folder. The folder's files are written before the HTML file, so a failed export never leaves an
  HTML file pointing at a file that was not written.
- **An export never overwrites the document's own file**, and remote images stay links, as on screen, until the
  setting arrives in milestone 8.
- **The vault attachment folder case in section 9 waits for milestone 7**, which brings vault link resolution. The
  unit tests cover images in the document's folder and a sibling folder.

### 12.4 Milestone 5 as built

Milestone 5 (2026-12-05) adds CodeMirror to the page, a tab strip in the title bar, saving, and session restore.
Markpad opened an invented note, quit, and started again with no arguments: the tab came back, and a second file
named on the command line opened beside it. The Save, Save As and close dialogs were not driven by hand. Spike 2's
measurements are in section 4.3. Where it differs from the sections above:

- **A Markdown file opens in Source mode** until Live Preview arrives in milestone 6, and the mode button switches
  between Source and Read. `openMode` arrives with the settings in milestone 8. A file without a Markdown extension
  opens in plain-text mode and has no Read mode.
- **The page keeps one editor and one CodeMirror state per tab**, and swaps the state on a tab switch. It sends edits
  in batches every 50 ms, and the cursor and scroll position after a 1 s pause. Save, Save As, closing a tab, switching
  mode, exporting and quitting first ask the page to flush its pending edits, and wait up to 2 s for the answer.
- **Versions, not checksums.** Each batch names the version it was made against and the next one. The host applies a
  batch only to that version; any other batch makes the host send the page the workspace's text again. The checksum
  message in section 4.6 is not built yet, so a page that drifts without a version gap goes unnoticed until the tab
  is loaded again.
- **The bridge types are written by hand on both sides**, with tests for each message. The JSON-schema generator and
  the schema test wait for a later milestone.
- **The page's tab identifier is the workspace's GUID**, written as 32 hexadecimal digits, so a restored tab keeps its
  identifier.
- **The window's view model is split by region**: the tab strip, the outline, the notice bar, and the tab commands,
  each a view model of its own, so no file passes the 500-line ceiling.
- **Find, replace and go to line are CodeMirror's own panels**: Ctrl+F opens find with replace, and Ctrl+G opens
  go to line. The window's own shortcuts (Ctrl+O, N, S, Shift+S, W, E, Tab and Shift+Tab) are bound in the window,
  and the page forwards them when it has the focus.
- **Not built yet:** the side view with scroll sync, line-number and wrap toggles, dragging tabs to reorder them,
  middle-click to close, and reopening a closed tab (PRD TAB-3); the side view and the last two were dropped later.
  The toggles and dragging were built later the same day: dragging with the tab menus (section 8's title bar
  notes), and line numbers and wrapping as settings, in the settings window and `settings.json` (section 12.8).
  On 2026-12-10, in the app, a `preferences` message turned the gutter and wrapping off and on again in a plain-text
  tab, and a tab dragged along the strip kept its new place. Spike 2's checks by hand ran on 2026-12-11, all but
  IME and Narrator (section 4.3).

### 12.5 Start screen and recent files

Added after milestone 5 (2026-12-05), at Matt's request: with no tab open, the window shows a start screen with
Open file, New file, and the recent files as cards. A card opens its file; a file that is gone is refused and taken
off the list. Where it differs from the sections above:

- **`Markpad.Adapter.Settings` arrives early, with only the app state.** It reads and writes `state.json`, which holds
  the recent files and nothing else yet. `settings.json`, its validation and the settings window still come in
  milestone 8. Because adapters never reference each other, it writes `state.json` beside itself and moves it into
  place rather than using the documents adapter's atomic save.
- **The workspace owns the list**, as section 2 says: it records each file it opens or saves, keeps 10, and forgets a
  file it finds gone. Tabs restored from the session are not added, since they were opened in an earlier run.
- **The start screen shows only when no tab is open.** Session restore still brings back the last run's tabs, so a
  start with tabs to restore shows them, not the start screen. The page is hidden behind it rather than covered,
  because the WebView is a native window.

### 12.6 Milestone 6 as built

Milestone 6 (2026-12-05) adds Live Preview, the formatting toolbar and right-click menu, table editing, and pasting
images. A Markdown file and a new tab open in Live Preview; Ctrl+E switches between Live Preview and Read, and the
Source button or Ctrl+Shift+E switches to Source. In the window, an invented note showed every entry kind; a bold
word rendered as the cursor left its line; a checkbox click toggled `[ ]`; Ctrl+click on a link opened the linked
note; Tab moved between a table's cells and realigned it; and a pasted image was saved in `assets` and shown. Matt
dropped `bed (east).jpg` from File Explorer: it was copied to `assets` unchanged, linked as
`assets/bed%20%28east%29.jpg`, and rendered once the cursor left the line. Where it differs from the sections above:

- **The map's entries are short arrays** in the `livePreviewMap` message: a style with its kind (and a link's
  address), hidden syntax, a list bullet, a task box, and a widget with its HTML. A widget is a block only when it
  covers whole lines; an image or math inside a paragraph is an inline widget. The page draws quotes, callouts and
  headings as line styles, so a letter typed at a heading's end takes its size at once rather than when the next
  map comes (fixed 2026-12-11).
- **`mapNow` is a message of its own**, sent after the waiting batch, rather than a mark on `changes`.
- **A double-click selects the word under its first click** (`clicks.ts`, Matt, 2026-12-06). The first click shows
  its line's hidden syntax and moves the text, so the editor's own double-click took whatever moved under the
  pointer, often a `*`. The page's paper is drawn on a layer beneath the editor's selection, not as the content's
  background, which had covered every selection in Live Preview.
- **The editor reports its visible range** 120 ms after scrolling or typing settles. Until it has, the host maps the
  first 4,000 characters. A map made from an older version than the one the host last sent is dropped. Typing
  counts (fixed 2026-12-08): a new tab reports its empty view as 0 to 0, which maps two characters, and a document
  shorter than the window never scrolls, so text typed into one stayed unrendered until the tab was selected again.
- **Above 1,000,000 characters, a Live Preview tab shows as Source** with a notice (PRD QUAL-2). The limit counts
  characters of session text, not bytes on disk. Read mode still renders such a file. The notice, not the status bar
  the PRD names, says why.
- **The toolbar is the window's**, an Avalonia bar above the page, and runs the page's commands through `command`
  messages. Its buttons take the focus when clicked so that focusing the WebView afterwards gives the editor the
  keyboard again. As Quill's does (Matt, 2026-12-06), it offers the kind of line as one list, normal text and
  headings 1 to 6, rather than a button for each heading, and the list shows the cursor's line as the page reports
  it in `block` messages; a report changes the list without sending a command back. The other buttons are icons
  from Fluent UI System Icons (section 13), drawn as vectors rather than from Windows' icon font, which Windows 10
  and Linux lack; each carries its name for screen readers and its shortcut in its tooltip. The groups (the list,
  inline formats, blocks, inserts) sit centered over the page and wrap a group at a time. The right-click menu is the
  page's own; cut, copy and paste are not in it, and their keys work.
- **The buttons show the formats the cursor is in** (added 2026-12-06, after Quill's toolbar): the `block` message
  also names them, and their buttons show the icon in the accent color on a light tint. Bold, italic and code come
  from the editor's Markdown parse, so the cursor anywhere in `**two words**` is in bold. A list, task or quote is
  on when the cursor's line starts with its marker, the same test its command uses to take the marker off. The on
  state is a style class, so a screen reader does not hear it yet; the buttons are not toggle buttons, since a
  toggle button changes its own state on a click before the page answers.
- **A small box under the link at the cursor** (added 2026-12-06, after Quill's link tooltip) shows its address,
  with Open, which follows it as Ctrl+click does, Edit, which changes the address in a field in the box (Enter
  saves, Escape leaves it), and Remove, which keeps the link's text. It is the page's own, in `links.ts`, and covers
  what the editor parses as a link: `[text](address)` and `<address>`. An address with a space or a parenthesis is
  written in angle brackets. A reference link, a wikilink and a bare address get no box, and neither does a
  selection, so selecting text does not make it come and go.
- **The Image button picks a file** (added 2026-12-06, after Quill's image button), rather than inserting
  `![image](image.png)` for the user to fill in. The dialog starts in the document's folder, and the image is saved
  in the attachment folder and linked at the cursor, as a dropped image is. An untitled tab says to save first
  without opening the dialog, and a file Windows refuses to read gets a notice. The right-click menu's Image asks
  the host for the same dialog; the page has no image command of its own.
- **The status bar** (added 2026-12-06, PRD EDIT-9) sits at the right under the page, as Obsidian's does: the
  cursor's line and column, the word count (`12 of 245 words` while text is selected), and the encoding and line
  ending a save writes. The page counts words, so a selection and the document are counted alike: runs of letters
  and digits, with an apostrophe or hyphen inside a word, and each CJK character as a word, so Markdown's own marks
  count as none. It reports in `selection` messages 150 ms after typing or the cursor stops, and once when Read mode
  shows a tab; Read mode shows the document's count alone. The encoding and line ending come from the workspace's
  snapshot: an untitled tab shows UTF-8 and CRLF, which its first save writes, and a code page other than UTF-8 or
  UTF-16 shows the name Windows gives it. The line ending is the one most lines have, so a file with mixed endings
  shows only that one.
- **The document bar shows the file's folder** (added 2026-12-06, PRD TAB-1 and NAV-6) before its title, faint,
  as Obsidian shows a note's folder, so two open files of the same name, such as two `SKILL.md` files, can be told
  apart without widening their tabs. When another open tab's file of the same name is in a folder of the same name,
  the folder above shows too; never more than two folders show, and the tab's tooltip has the full path. Only the
  folder the file is in is a link. Clicking it lists that folder in place of the page, on a page of its own: its
  folders, then its files, each by name, with the tab's own file in bold. A folder's row lists it; a file's row opens
  it in a tab, or selects the tab that shows it. While a folder is listed the bar shows its name after the folder it
  is in, which is a link that goes up, and the read and edit button, the document menu, the toolbar and the status
  bar are hidden. Clicking a tab, the selected one included, or pressing Escape shows the page again. The page is
  hidden rather than covered, as for the start screen. `IFolderReader` in `Markpad.Adapter.Documents` lists a
  folder off the window's thread, keeping hidden entries (PRD OPEN-12) and leaving out the files Windows marks as
  system files, such as `desktop.ini`; a folder Windows will not list says so. Every file is listed, and one Markpad
  cannot open gets the notice it gets from File > Open.
- **Links to headings are suggested** (added 2026-12-06, PRD EDIT-11) in Live Preview and Source mode, through
  `@codemirror/autocomplete`, already installed with CodeMirror and now pinned. After `](#` each heading shows with
  its anchor beside it, and choosing one inserts the anchor; after `[[#` each heading's text shows once, and choosing
  one inserts the text. The host sends a tab's headings in a `headings` message, with Markdig's anchors, so a link
  the editor completes is one the rendered page follows: Live Preview's after each typing pause, from its map, and
  Source mode's only when the tab is shown, so a heading typed in Source mode is not suggested until the tab is
  shown again. What is typed narrows the list by text or anchor, anywhere in either and without regard to case, and
  the list keeps document order. These are the editor's only suggestions, so lang-markdown's HTML tag completion
  stays off. A link to a heading in another file, as `other.md#` or `[[Note#`, is not completed.
- **Copy link to heading** (added 2026-12-06, PRD NAV-7) is the outline's right-click menu. `IHeadingLinkWriter` in
  `Markpad.Adapter.Markdown` writes the link, since it knows vaults and Markdig's anchors: in a vault,
  `[[Note#Heading]]`, naming a `.md` note without its extension and leaving out the characters a wikilink cannot
  hold (`#`, `|`, `[`, `]`, `^`), which GitHub's anchors drop too, so the link still reaches the heading; elsewhere,
  `[Heading](note.md#anchor)`, with the text's Markdown characters escaped and the file name's spaces, parentheses,
  `#` and `%` percent-encoded. Either names the file alone, so it works from a document in the same folder, or
  anywhere in the vault; a tab never saved gets `[Heading](#anchor)`. Markdig gives a heading of punctuation alone
  the anchor `section`, so every heading it renders has a link; the menu item is disabled only for a heading with no
  anchor, outside a vault. Right-clicking a heading also selects it, which moves the page and the cursor to it, as a
  click does.
- **List continuation is CodeMirror's** (`@codemirror/lang-markdown`'s Enter), and Tab and Shift+Tab indent and
  outdent anywhere outside a table (PRD EDIT-7).
- **Tables are found by their lines**, not the editor's syntax tree, since the editor parses CommonMark without
  tables. A pipe inside a code span or escaped with a backslash does not split a cell, as in Markdig. Realigning
  rewrites only the table's lines whose text changes, and pads short rows rather than dropping cells. Widths count
  characters, so wide characters such as CJK or emoji misalign the pipes. Adding and removing rows and columns is in
  the right-click menu only. A block's source shows in a fixed-width font while the cursor is in it.
- **The page sends a pasted or dropped image's bytes**, not a dropped file's path. A pasted image is encoded as PNG
  in the page; a dropped image keeps its format. A paste that also holds text, as a copy from a spreadsheet does,
  pastes the text.
- **Attachments live in `IAttachments`**, in `Orchestrator.Workspace` beside the workspace rather than in it, and
  `IAttachmentWriter.WriteAsync` takes the bytes as an array and returns the path written, or nothing when Windows
  refused. The folder is always `assets` beside the document until the setting arrives in milestone 8 and the vault's
  in milestone 7. A pasted image is named `Pasted image` and the local time; a dropped one keeps its name, with each
  character Windows refuses made a hyphen; a taken name gets a number, as `plan 2.png`. An untitled tab refuses
  images with a notice, as do images over 50 MB and files that are not PNG, JPEG, GIF, WebP, SVG, BMP or AVIF.
- **The window takes its document services as one record**, `DocumentServices`, so its constructor stays within the
  analyzers' limit of seven parameters.
- **Not built yet:** following a link inside a widget, such as a table cell; anchor links in Live Preview; callout
  colors by kind, which Read mode has; and the status bar's switch between plain text and Markdown (PRD PLAIN-2),
  built later (section 12.13). The first three were built later too: callout colors by kind with milestone 7
  (section 12.7), and on 2026-12-10 Ctrl+click on a link in a table cell and on an `#anchor` link, in a paragraph or
  a cell, was found to work in the app: a web link goes to the host, and an anchor scrolls the editor to its heading
  and puts the cursor on it.
  Pipe tables cost Markdig about 47 ms to parse per 100 KB
  of tables, so a document made mostly of large tables maps more slowly than spike 6's measurements.

### 12.7 Milestone 7 as built

Milestone 7 (2026-12-05) adds the Obsidian syntax: wikilinks, embeds of images and notes, callouts, comments, tags
and block identifiers. Each one is parsed, written as HTML and mapped for Live Preview, and wikilinks resolve across
a vault. Highlights were already built with Markdig's emphasis extras. A pasted or dropped image now goes in the
folder the vault's `.obsidian/app.json` names. In the window, an invented vault showed wikilinks, an unresolved link,
tags, a hidden comment, callouts in their kinds' colors, a nested callout and two embedded sections, in Live Preview
and in Read mode. Ctrl+click on `[[#Callouts]]` moved to the heading, a folded `[!faq]-` callout opened on a click,
and clicking `[[Seed list]]` opened the note in a tab. Saving an image into a vault was checked by unit tests only,
not in the window. Where it differs from section 4.2 and the sections above:

- **Callouts replace Markdig's alert blocks**, so `UseAlertBlocks` is gone. A quote whose first line starts with
  `[!kind]` becomes a `CalloutBlock`, a `QuoteBlock`, after parsing, at any depth. The HTML keeps GitHub's classes,
  `markdown-alert markdown-alert-<kind>` and `markdown-alert-title`, rather than `div.callout`, so GitHub alerts
  render as before and github-markdown-css styles them. `important` and `caution` stay GitHub's kinds rather than
  Obsidian's aliases. The other aliases map to Obsidian's 13 kinds, and an unknown kind shows as a note. A callout
  with no title shows its kind as written, with a capital letter. A foldable callout is `<details>`, open for `+`;
  Live Preview shows every callout open.
- **A note embed is a block only when it is alone in its paragraph**; elsewhere `![[Note]]` shows as a link. It is a
  `<div class="markdown-embed">` holding a link to the note, then the note's text with its links rewritten to read
  from the shown document's folder. It stops with a visible line (`markdown-embed-stopped`) for a note not found, a
  cycle, a fourth level, a note over 1 MB, or a heading or block the note does not have. A file that is not Markdown
  shows as a link. In Live Preview a note embed is a block widget made again on every map, so a change to the
  embedded note shows at the next map.
- **An image embed takes a size** as `![[tomato.png|300]]` or `|300x200`; any other label is its alternative text.
  An image named without a folder that is not beside the document is looked for in the vault (PRD IMG-2), for a
  Markdown image as well as an embed.
- **Link resolution runs on the rendering thread**, not a background one. The index is built on first use and
  rebuilt on a miss only when it is more than 5 seconds old, so a note written since shows within 5 seconds rather
  than on the next render. Vault roots are cached for 5 seconds, and at most 8 vaults are indexed. A name with a
  folder is tried beside the document first, then from the vault's root. `.md` is added unless the name ends in `.md`
  or `.markdown`. A name with a drive, or a character Windows refuses, stays unresolved. An unresolved link keeps the
  written name as its address, and Ctrl+click on it says it was not found. A link to a note on another drive, which
  only a junction makes, gets a `file:` address that the sanitizer drops.
- **Headings and blocks.** `[[Note#Heading]]` addresses the heading by its GitHub anchor. Following it opened the
  note without scrolling to the heading until 2026-12-10 (section 12.19). `[[#Heading]]` in the same document moves to
  the heading in both modes; Live Preview finds it among the headings, so a footnote anchor there gives a notice
  instead, as a block anchor did until 2026-12-10 (section 12.19). `^id` gives
  its block the `id` `^id`; in a list item the item takes it, and in a heading it stays text, so a heading keeps its
  anchor. A heading holding a tag or a wikilink gets its anchor again after parsing, since Markdig's identifiers leave
  out inlines they do not know.
- **A wikilink shows its target as written**, as `Seed list#Tomatoes`, not as Obsidian's `Seed list > Tomatoes`.
- **An unclosed `%%` hides the rest of the document**, as in Obsidian. A comment inside a paragraph leaves the spaces
  around it.
- **Live Preview** styles a wikilink as `wikilink` or `unresolved`, with its address for Ctrl+click, and a tag as a
  pill. Callouts take their kind's color (`cm-lp-callout-<kind>`) and style their title; one with no title shows its
  kind as an inline widget over the marker. Widgets now carry their links, so Ctrl+click follows a link in a table
  cell or an embed. A nested quote hides its own `>` on each line; milestone 6's map hid the outer one twice. A table's
  widget keeps its links' resolution until the table's text changes.
- **The vault's attachment folder** comes from `IVaultReader` in `Adapter.Markdown`, so `Orchestrator.Workspace` now
  references it. A missing setting or `/` means the vault's folder; `./folder` is beside the note; anything else is
  from the vault's folder. A folder outside the vault, or an `app.json` that cannot be read, means the vault's folder.
  Outside a vault the folder is `assets`, as before. The image is linked with a relative Markdown link, never a
  wikilink, whatever the vault's link setting.
- **Not built yet:** hover previews of links (built 2026-12-11, section 12.23), and what milestones 5 and 6
  left: the side view and reopening a closed tab. No test covers the index visiting a junction's
  folder once, since the fake file system has no junctions.

### 12.8 Milestone 8 as built

Milestone 8 (2026-12-05) creates `Markpad.Adapter.Shell` and gives `Markpad.Adapter.Settings` the settings file. The
window menu gains Settings… (Ctrl+,) and Make Markpad the default app…, and the window remembers whether the outline
is shown and how wide it is. In the window, the settings window opened with the settings in effect, refused an
images folder of `../elsewhere` with its reason, and closed on Escape without saving. Starting `Markpad.exe` with an
invented file while Markpad ran opened the file in the running window, and the second process exited with 0 in about
1.3 seconds. Hiding and showing the outline wrote it to `state.json`. Make Markpad the default app was not run,
since it writes to the registry; unit tests cover it against a fake registry. Where it differs from sections 6, 7
and 8:

- **Settings are read with `JsonNode`, key by key**, not bound to an options type. A missing key takes its default;
  a value of the wrong type or out of range takes its default and is reported; a key that is not a setting is
  reported and kept. The report is a notice that stays until dismissed. A file that is not a JSON object is
  unreadable: Markpad runs on the defaults, says so, and refuses to save over it. Saving writes the file's other keys
  back as they were, leaves out every setting equal to its default, and adds `$schema` with the address of
  `settings.schema.json` beside the program. The schema is written by hand; a unit test checks that its keys and
  defaults are Markpad's.
- **Settings take effect at once** through `ISettingsStore.Changed`: the theme, the page's color scheme, open mode,
  new tab mode, remote images, the images folder, the editor's font, line numbers and wrapping, and the Live Preview
  limit. `restoreSession` takes effect at the next start, since the workspace takes it when it is created, so
  `Composition` reads it before registering the workspace. With it off, quitting asks about each unsaved tab and
  Cancel keeps the window open. A file edited by hand is read at the next start.
- **The settings window covers 10 of the 13 settings.** `autosave` and `sourceSideView` were read and kept but not
  built, and have since been removed (sections 12.13 and 12.15); `previewSizeThreshold` is in the file only. Edit
  settings.json opens the file in a tab, writing it first when there is none.
- **The editor's settings reach the page in a `preferences` message**, sent when the page is ready and on every
  change. Line numbers and wrapping are CodeMirror compartments in every tab's state, so a change keeps each tab's
  undo history. The font and size apply to Source and plain text only; Live Preview keeps its reading font, hides
  line numbers, and always wraps.
- **`state.json` holds the outline's layout** beside the recent files, and every write goes through
  `IAppStateStore.UpdateAsync`, one at a time, so the two never overwrite each other. A width outside 120 to 1200
  pixels reads as the nearest one. The window writes the layout when the outline is shown or hidden and when a drag
  of its edge ends, not at quit. Window positions are not kept yet. A first run hides the outline (added
  2026-12-08): Matt found it took space he never used, so it waits for the title bar's button, and a `state.json`
  written before keeps the choice it holds.
- **Single instance.** `Program.Main` builds the services first. On Windows it claims a mutex named
  `Local\Markpad`; a start that cannot claim it sends its arguments, made full paths, over the pipe
  `Markpad-<session id>`, which accepts only the same user, and exits. A start whose send fails after 5 seconds runs
  on its own rather than open nothing. The running instance opens the files once its own start has finished, then
  restores and activates its window; the sender calls `AllowSetForegroundWindow` so Windows lets it come forward.
- **Registration runs from the menu only.** It writes the keys section 6 lists and opens Default apps at Markpad.
  The capabilities list only the Markdown extensions (section 12.52), as PRD open question 4 decided; `.txt` and `.log` are in Open with.
  Unregistration came with the installer in milestone 9. The File > Open dialog's hidden items are unchanged.
- **Restart registration** asks Windows to restart Markpad after an update or a restart of Windows, not after a crash
  or a hang.
- **Not built yet:** the side view and autosave, both dropped since, and what milestone 7 left. Logging came later
  (section 12.12).

### 12.9 Milestone 9 (PDF) as built

The first half of milestone 9 (2026-12-05) adds Print… (Ctrl+P) and Export as PDF… to the document menu (PRD
EXP-4), which moves to a document bar above the document. Releases, updates and the clean-machine checklist are the
second half (section 12.10). In the window, an invented sample with an image, a table, a callout, math, highlighted
code, a Mermaid diagram and task boxes was exported as PDF from Live Preview and came out as one Letter page with all
of them, white paper, and the title, date and page number in the margins. Ctrl+P pressed in the page opened the
print dialog with the same preview, and was cancelled. The window's theme setting could not be changed without
writing the user's settings, so dark-theme printing was checked by printing a page with `render.css` from Edge with
dark mode forced: the screen was dark and the print light. Where it differs from section 4.5:

- **Both print the document as Read mode renders it, whatever mode its tab is in.** `PrintViewModel` flushes the
  tab, renders its text with `DocumentRenderer`, and sends the page a `print` message with the title (the file name
  without its extension) and the HTML. The page fills a print copy, `#print`, which only print media shows, then
  answers `printReady` once Mermaid, KaTeX and highlight.js have drawn and every image has decoded; images there load
  eagerly, since a hidden lazy image never loads. The host waits 60 seconds for the answer. The page takes the title
  as its own, so the PDF's title, its header and the print dialog's suggested file name use it.
- **The PDF comes from WebView2 directly**, through `CoreWebView2.PrintToPdfAsync` on the route A channel, not the
  WebView's `PrintToPdfStreamAsync`, whose settings cannot print backgrounds or leave the page's address out of the
  footer. Backgrounds print; the header has the date and title and the footer the page number. Paper is A4 where the
  region measures in metric and Letter elsewhere; margins are WebView2's own. Print uses `ShowPrintUI` with the
  browser's dialog, where the user picks the printer, paper and margins.
- **Printing is always light.** `render.css` takes GitHub's combined sheet and the dark highlight.js theme for screen
  only, and their light sheets for print, since the combined sheet's colors sit inside `prefers-color-scheme`
  queries that still match dark while printing. Exported HTML prints light for the same reason. Mermaid draws the
  print copy in its light theme, and never from the cache: a cached drawing repeats the ids its arrowheads point to,
  which then find the hidden screen copy first and print no arrowheads. `@page` and the root are white, or the
  margins print in the WebView's own background, which is the window's grey.
- **Ctrl+P goes to the host** from the page as from the window: the browser's own print would print the print copy
  before the host has filled it.
- **The document's commands moved to a document bar**, as Obsidian has, above the formatting toolbar: the tab's
  title on the left (a Markdown file's name without its extension), and on the right a button that switches between
  reading and editing (a book while editing, a pencil while reading; Ctrl+E) and a ⋮ menu with Save, Save as, Source
  mode, Export as HTML, Export as PDF, Print and Close. The chevron on the selected tab and the Source and Read
  buttons in the title bar are gone. A plain-text tab's bar has no read/edit button and no Source mode. Obsidian's
  back and forward buttons are not there, since Markpad keeps no navigation history yet.
- **Read mode and Live Preview show the document as a page**, as a word processor does: white paper, at GitHub's
  reading width with a shadow, on the light grey that the selected tab, the document bar, the formatting toolbar and
  the outline share, below a darker title bar (light theme `#E8E8E8`, `#F3F3F3` and white). Source mode and plain
  text stay a full-width editor. In the dark theme the page is GitHub's dark background on the tab's grey.
- **A chevron at the right of the title bar lists every open tab**, as Obsidian's does, for when the strip cannot
  show them all: Close all, then each tab with a check on the selected one and a dot on unsaved ones. Close all
  closes the selected tab last, selects each unsaved tab while it asks about it, and stops at a tab the user keeps.
  When the tabs do not fit, the strip shrinks and scrolls to the selected tab, and the New tab button stays beside it.
- **The outline moved to the right of the document**, as Obsidian's right sidebar, so the document and its title
  start at the window's left edge whether the outline is shown or not. Its button moved with it, from beside the
  window menu to beside the tab list, and shows a panel docked right (Segoe Fluent Icons `E90D`).
- **The notice after an export offers Open** (added 2026-12-07, PRD EXP-7), for HTML and PDF alike, which opens the
  file the export wrote in its default app, through the same launcher as a link to a file, without asking first: the
  user chose the file a moment before. For the HTML-with-folder form it opens the HTML file. The notice bar holds the
  file until its message changes or is dismissed, and keeps the message after opening; when Windows refuses, the
  message says `Windows could not open` and the file's name. An export that was refused offers nothing.
- **Copy buttons in Read mode** (added 2026-12-07, PRD NAV-8) are one button, `copy.ts` in the page, that shows at
  the top right of the code block or drawn diagram under the mouse. It sits in the body, outside `#read`, so morphdom
  never removes it and a text selection never takes it in, and it hides once its block leaves the page or Read mode
  ends. A code block copies its `code` element's text without the line break Markdig ends it with; math and a
  diagram Mermaid could not draw get no button. A diagram is drawn again by the render package's `lightDrawing`, in
  the light theme and out of the cache as printing draws it, then made a PNG at twice its size (no side over 8192
  pixels) on white, from a `data:` address: Chromium draws Mermaid's HTML labels from one without tainting the
  canvas. The page writes to the clipboard itself with `navigator.clipboard`, during the click, so nothing goes
  through the host. In the window the buttons showed in place and the copies were checked with the page's
  clipboard functions replaced by recorders; a copy to the real clipboard was not made, to keep the user's.
- **A slash menu in Live Preview** (added 2026-12-07, PRD LIVE-10) is a completion source, `slash.ts`, beside the
  headings' in `completions.ts`, which now lists every source the editor has: CodeMirror's autocompletion takes one
  list of sources, and a second `autocompletion` extension with its own list does not combine with the first. The
  menu opens when the text before the cursor is `/` and letters, at the start of a line with nothing after the
  cursor, outside fenced and indented code, HTML and comments, and only where Live Preview adds the `slashMenu`
  facet. Its items keep their order while the filter matches them equally. Choosing one removes the `/` and its
  letters and runs the toolbar's command in the same change, so one undo takes both back; callout (`> [!note]`),
  math, Mermaid and the rule, which the toolbar lacks, are inserted as the toolbar inserts a table, with the cursor
  inside and no sample content. Image removes the text and asks the host for a file, as the right-click menu does.
  Two fixes to the toolbar's commands came with it: a block put on an empty line just under text now gets a blank
  line before it, which kept a rule from turning the text above into a heading, and a heading or list marker put on
  an empty line now leaves the cursor after it. The completion list, the headings' included, is drawn like the
  right-click menu, in the window's font, with each block's Markdown at the right. In the window, a slash on a new
  tab listed every block in order, `/rul`, `/h2`, `/cal` and `/merm` inserted their blocks with the cursor in place,
  and a slash inside the Mermaid fence or in Source mode opened nothing.
- **A marker typed over a selection wraps it** (added 2026-12-08, PRD EDIT-12), in `markers.ts`, an input handler
  that `formatBindings` adds in Live Preview and Source modes. `*`, `_`, `` ` ``, `~` and `=` put the character on
  both sides of every selection, as one change, and keep the text selected, so a second press adds a second pair:
  Markpad's Markdown has `~~` strikethrough and `==` highlight, and one `~` or `=` alone renders as itself. It
  leaves the character to type as usual when any selection is empty, or starts or ends in code, HTML or a comment,
  and while an input method is composing.
- **More table commands** (added 2026-12-08, PRD LIVE-11) in `tables.ts`: add a row above (not above the header,
  which stays the header), add a column left, align a column, and delete the table. Aligning sets the column's
  delimiter cell to `:--`, `:-:` or `--:`, and the same command again sets it back to `---`, as the formatting
  commands take their own formatting off. Delete table removes the table's lines, and one of the blank lines around
  it when it stood between two, and leaves the cursor where it was. The right-click menu gained submenus
  (`menu.ts`): an item can hold items of its own, opened beside it on hover, click or the right arrow key, and
  closed by the left arrow key or by moving to another item. In a table the menu starts with Row, Column and Delete
  table, rather than one long list.
- **The table size picker** (added 2026-12-08, PRD LIVE-12) is drawn by the window, not the page:
  `TableSizePicker` is an 8 by 8 grid in a flyout below the toolbar's Table button, as `TabListMenu` is made in code.
  A size it inserts goes to the page as the `command` message's `table`, with `columns` and `rows` beside it
  (`HostMessageWriter.Table`). The page builds the table from them and keeps each side within 1 and 8, so a message
  the page reads is never a reason for a huge table. A `command` message without a size, as the slash menu and the
  right-click menu send, still inserts two columns and one row. The grid's top row is the header, so the rows
  count it, as Word's picker does.
- **Emoji suggestions** (added 2026-12-08, PRD EDIT-13) come from Markdig's own table, the one the pipeline
  renders with, so the editor never suggests a shortcode that stays text. `Markpad.Adapter.Markdown` lists it
  through `IEmojiCatalog`, and `DocumentView` sends it in an `emoji` message each time the page is ready, as it does
  the preferences, so a page that loads again has it too. The list is 1,603 pairs of code and emoji, under 60 KB
  as JSON, sent once per load rather than with each tab. The page makes it into one completion list when it arrives
  (`emoji.ts`), beside the heading and slash completions in `completions.ts`. It matches codes that start with what
  is typed, then codes with a later word that does, rather than CodeMirror's fuzzy matching, which listed
  `:registered:` for `:seed`. A shortcode starts at a colon after
  the start of a line, a space or an opening bracket or quote, with two characters typed, so times and `note:` do
  not open the list; inside code nothing is suggested. Choosing a suggestion writes the shortcode, not the emoji,
  so the file stays as GitHub and Obsidian users write it.
- **Code-language suggestions** (added 2026-12-08, PRD EDIT-14) come from the page itself, not the host: the
  render package, which the page already loads to draw Read mode, lists highlight.js's common languages under
  their names and aliases, with math and Mermaid (`codeLanguages` in `code.ts`). So the list is exactly what Read
  mode highlights or draws, and no message carries it. highlight.js loads the first time a fence asks for the list,
  as it does the first time a document has a code block. `languages.ts` lists languages only after an opening
  fence, which it tells from a closing one by the syntax tree: the `FencedCode` block must start on the cursor's
  line. It waits for one typed character, since a list open after a bare fence would take the Enter that starts
  the block's first line. It matches names that start with what is typed, as the emoji suggestions do. The list
  holds 109 names for 38 languages, and highlight.js's aliases are many and odd (`pluto` for Lua, `pm` for Perl),
  so each language's own name comes before every alias: `p` lists `python` fifth rather than after `patch`.
- **Dropped and picked files** (added 2026-12-08, PRD IMG-11) are linked where they are and never copied, which
  Matt chose so that no file is ever duplicated: before, dropping a photo from the document's own folder made a
  second copy in a new `assets` folder. The page sends a `filesDropped` message with the files through WebView2's
  own `chrome.webview.postMessageWithAdditionalObjects`, and `WebView2ResourceChannel` reads each file's path from
  the native message's `AdditionalObjects`, since the page itself never sees a path. Avalonia's WebView reads the
  page's other messages; this one carries only the tab, and the native event is the only place its files appear.
  The Image button's dialog gives the path of the file picked. `Attachments.Link` writes the link: a relative path
  from the document's folder, with `..` when it is elsewhere, or a `file:///` address on another drive, which no
  relative path reaches. Any file can be dropped: an image is linked with `![name](path)` and any other file with
  `[name.ext](path)`. An image's link is inserted as a block with the cursor on the line below it, made at the end
  of the document if need be, since Live Preview shows the Markdown of the line the cursor is on, and a dropped image
  should show at once. A pasted image has no file to link, so it is still saved in the attachment folder (PRD
  IMG-9), and so is a dropped image on a page without WebView2's bridge, which gives no path.
- **Not built yet:** printing a plain-text tab (PRD PLAIN-5, built later, section 12.15) and a choice of paper or
  margins for the PDF (built later, section 12.21). A print dialog that is open while the tab changes keeps the
  preview it has.

### 12.10 Milestone 9 (releases and updates) as built

The second half of milestone 9 (2026-12-05) makes releases and keeps Markpad updated, as Matt decided PRD open
question 2 and section 6.13: Velopack installs and updates Markpad, GitHub Actions builds and publishes every
release, and an installed copy updates itself from the repository's GitHub releases. It also writes the manual
checklist, `docs/CHECKLIST.md`. Velopack packed a 76 MB Windows installer from a local publish while this was built;
the workflows have not run yet, and nothing has been installed: installing on the development machine would move its
registration, so installing, updating and the rest of the checklist wait for the first release and a clean machine.
Where it differs from section 6 and the plan:

- **Two workflows.** `.github/workflows/build.yml` builds the solution and runs the .NET and TypeScript tests on
  Windows, on each push to `main`. `.github/workflows/release.yml` runs only when Matt starts it on `main`. It works
  out the version, runs the build workflow, publishes Markpad self-contained and ReadyToRun for `win-x64` and for
  `linux-x64` and packs each with Velopack, then tags the commit and publishes the GitHub release with the Windows
  files: the installer, the portable zip, the full and delta update packages, and `releases.win.json`, the feed an
  installed copy reads. A second upload adds the Linux files to the same release with `--merge`: the AppImage,
  its update packages and `releases.linux.json` (section 12.11). Every action is pinned to a commit.
- **Versions are the house SortVer**, `YYYY.MMdd.N` (`devops-git-conventions`): the build date in UTC and that
  day's sequence, which the workflow counts from the tags already there. The pipeline tags, never a person, but here
  it tags the commit a person chose to release rather than every merge, since `main` takes Matt's commits directly.
  Velopack reads versions as semantic versions, so the package version drops the month's leading zero (`2026.116.1`
  for the tag `2026.0116.1`); the skill names the two forms the same version. The program carries the package form
  as its version and the tag as its informational version.
- **`Markpad.Adapter.Updates`** wraps Velopack's update manager, reading the repository's full releases, never its
  prereleases, through `GithubSource` with no token. `IAppUpdates.PrepareAsync` checks and downloads in one call,
  and a ready update is kept, so later checks report it without going online. A check never throws: anything Velopack
  or the network throws becomes `UpdateStatus.Failed`, at the one boundary that catches `Exception`, and the next check
  tries again. A copy not installed by Velopack (a build, or the portable zip) reports `NotInstalled` and never goes
  online. `InstallAtExit` starts Velopack's updater, which waits for the process to end and installs silently.
- **The window** checks 10 seconds after it opens, so the check never slows a start, then once a day, while the new
  `checkForUpdates` setting is on (default on; in the settings window under Updates). Only a ready update shows,
  as a notice with Restart to update, which closes the window as its Close button does, so unsaved tabs are kept or
  asked about, then installs and starts Markpad again. Check for updates in the window menu checks whatever the
  setting, and says what it found. An update the user leaves installs when Markpad quits, from the lifetime's `Exit`
  event. Updates are never applied at startup.
- **The package id is `MarkpadApp`, not `Markpad`.** Velopack installs into `%LOCALAPPDATA%\<package id>` and
  deletes that folder on uninstall, and `%LOCALAPPDATA%\Markpad` already holds the session store with the unsaved
  text, `state.json` and WebView2's profile. The two stay apart, so uninstalling keeps the user's tabs and settings.
  The program, the shortcut and the entry in Installed apps are still named Markpad. Updates keep the program at
  `%LOCALAPPDATA%\MarkpadApp\current`, so the registration's path stays right across versions.
- **`Program.Main` runs Velopack first**, before the services or the single-instance check, as Velopack requires.
  On Windows the install and update hooks register Markpad with `IFileAssociations.Register`, at the installed
  program's path, and the uninstall hook calls the new `Unregister`. Each builds its own services, and Velopack ends
  the process after the hook. A registration Windows refuses leaves Markpad installed, and the window menu registers
  it again.
- **Unregistration** deletes the keys Markpad owns (both ProgIDs and `Software\Markpad`) and, from keys other
  programs share, only Markpad's own values (its `OpenWithProgids` entries and `RegisteredApplications\Markpad`),
  then tells Explorer. Missing keys and values are not errors.
- **The shortcut is in the Start menu only**, with no desktop shortcut.
- **`vpk` is a local .NET tool**, pinned in `dotnet-tools.json` at the repository root, which the workflows restore.
  There is no local script for releases. `vpk` cannot pack for Linux on Windows, so the Linux pack step is checked
  only by the workflow.
- **Every start of a build that was not installed by Velopack** creates an empty
  `%LOCALAPPDATA%\velopack\velopack.log`, Velopack's own; it is harmless and Markpad writes nothing else there.
  The portable zip runs no hooks, so a portable copy registers only from the window menu.
- **Releases are not signed, by Matt's choice (2026-12-05).** The browser and SmartScreen warn before the installer
  runs, and Smart App Control blocks it outright; `README.md` tells users what to expect and `docs/CHECKLIST.md`
  checks for it. Updates install without a warning. When signing comes, the pinned `vpk` already takes
  `--azureTrustedSignFile` for Azure Artifact Signing (formerly Trusted Signing), which signs the app, `Update.exe`
  and `Setup.exe` inside the existing pack step, with the workflow signing in to Azure through OpenID Connect and
  no secret in the repository. SignPath Foundation's free signing for open source was the alternative considered;
  it names SignPath as the publisher and signs outside the run, which fits `vpk pack` poorly.
- **The icon is a document** (Matt, 2026-12-08, in place of the notepad he chose on 2026-12-06): a white page with a
  folded corner and a blue band across it holding a white `#`, so it reads as a file at a glance, as document icons
  such as PDF's do. The `#` is as wide as its strokes and gaps are even, so its hole stays open at 32 pixels. It lives in `Markpad.Application.Desktop/Assets/Icon`: three SVG drawings (the full one for 32
  pixels and up, and pixel-by-pixel ones at 24 and 16 so the small sizes stay sharp), and `markpad.ico` (16 to 256
  pixels) and `markpad.png` (256, for the Linux package) built from them by `BuildIcon.cs`. That file runs by hand
  with `dotnet run` after a drawing changes, has Edge draw each size, and packs the pictures; the built files are
  committed, so neither the build nor the workflows need Edge. The exe carries the icon, so Explorer, the Start menu
  shortcut and files registered to Markpad show it; both windows set it from the resource; and `vpk pack --icon`
  puts it on `Setup.exe`.
- **Not built yet:** release notes; and macOS.
- **The workflows have run:** the first release, `2026.1206.1`, was published on 2026-12-06 (UTC) and installed. Its
  first attempt failed in the version job, which now copes with a day that has no tag yet. `2026.1209.1` was the
  first release with the Linux files, both channels in one release; its first attempt failed on a timing test that
  a busy runner could not meet, whose ceiling was raised. An installed copy on Matt's laptop updated itself to it, the
  first run of the update path. On 2026-12-11 the same copy went from `2026.1211.1` to `2026.1211.2` through the
  notice and Restart to update, and the registration that runs after an update added `.yml`, `.yaml` and `.toml`
  to "Open with" (section 12.26) while Default apps still offered Markpad for Markdown only. The rest of the
  checklist has not run: reinstalling an earlier release and quitting, the offline check, and the setting that
  turns the check off.

### 12.11 Linux as built

Matt asked for a Linux build that testers can download (2026-12-08), with macOS left out. It was built and tried in
a Docker container: Ubuntu 24.04, WebKitGTK 2.52 (`libwebkit2gtk-4.1`), Xvfb, with and without the openbox window
manager. It has not run on a real Linux desktop. No project or package was added. Where it differs from the design:

- **The page has a Linux route.** Avalonia's WebView on Linux is WebKitGTK, and its request event can only change a
  request's headers, never answer it, so route A's interception does not exist there. `WebKitResourceChannel`
  registers a `markpad:` URI scheme on the WebView's WebKit context, through P/Invoke (`WebKitNative`), marked
  secure and CORS-enabled. `markpad://app/...` and `markpad://resource/...` stand for `https://app.markpad/...` and
  `https://resource.markpad/...`, and the same `PageResourceServer` answers both, so routing, headers and the
  Content-Security-Policy stay in one place. `PageAddresses` chooses the scheme per system. The sanitizer keeps a
  `markpad:` address on an image and on nothing else; the policy allows `markpad:` images.
- **GTK has its own thread.** Avalonia runs GTK and WebKit on a GLib thread of its own, so every WebKit and GTK call
  goes through `GtkThread`, which queues work with `g_main_context_invoke`. Scheme requests already arrive there.
- **Theme.** WebKitGTK reports `prefers-color-scheme` from GTK's `gtk-application-prefer-dark-theme` setting, which
  `WebKitPage` sets from the window's theme whenever it changes.
- **Print and PDF.** Print opens GTK's print dialog through a WebKit print operation. Export as PDF prints to GTK's
  file printer, found by listing the printers first (WebKit cannot find it by name otherwise), on A4 or Letter from
  the region; a PDF that has not finished in two minutes is reported as failed. Unlike Windows, the PDF has no header
  or footer.
- **Window frame.** On X11 a window manager would draw its own title bar above Markpad's, so `Program` turns on
  Avalonia's drawn decorations for X11 (`X11PlatformOptions.EnableDrawnDecorations`), which Avalonia marks
  experimental; it suppresses that one diagnostic with a reason. Dragging the title bar moves the window. Windows
  ignores the option.
- **Icons.** The title bar, tab strip and document bar drew glyphs from Segoe Fluent Icons, which Linux does not have.
  They now draw paths copied from Fluent UI System Icons (MIT, as for the toolbar), in
  `Assets/Toolbar/WindowIcons.axaml`, on every system.
- **Data folders.** The session store and settings use .NET's special folders, created if missing (a new Linux
  account may have no `~/.local/share`): `~/.local/share/Markpad` and `~/.config/Markpad`.
- **Wording.** Notices that named Windows now say "the system", since they show on Linux too.
- **Left out on Linux:** `Markpad.Adapter.Shell` is not registered, so there is no single instance (each start opens
  its own window) and no Open with registration, and the window menu hides Make Markpad the default app. WebKitGTK
  does not give the page a dropped file's path, and Markpad never copies a dropped file, so a drop on the page does
  nothing; files open from the Open dialog, the folder pane, the start screen and the command line.
- **Releases.** The release workflow's Linux job downloads the last Linux release for a delta, as Windows' does,
  and the publish job adds the Linux files to the release. The AppImage needs WebKitGTK 4.1 on the machine; it does not
  carry it.
- **The released AppImage runs.** `MarkpadApp.AppImage` from `2026.1209.1`, made executable and run in a fresh
  container as a tester would (with `APPIMAGE_EXTRACT_AND_RUN=1`, since the container has no FUSE), shows the page
  and its images, and Check for updates reads `releases.linux.json` and reports it is the latest version.
- **The second Linux release runs, and the first updates to it** (2026-12-11, in the same container image). The
  AppImage from `2026.1211.1`, opened on an invented pair of notes, wrote its log in `~/.local/share/Markpad/Logs`
  with the version, system and .NET, and nothing else; drew Live Preview and Read mode with a table, task list,
  callout, math, highlighted code and a diagram; zoomed to 125%; followed `[[Seed list#Sowing dates]]` into a new
  tab at that heading; and opened the diagram in the viewer, where Save SVG showed GTK's dialog in the note's folder
  and wrote an SVG with no `foreignObject`. The AppImage from `2026.1209.1`, started in a fresh container, found
  and downloaded `2026.1211.1` on its own and offered Restart to update; Velopack's `UpdateNix` then replaced the
  AppImage file in place with one byte for byte the released `2026.1211.1`, and Markpad started again as
  `2026.1211.1` with its tab restored. It downloaded the full package, not the delta: a fresh AppImage keeps no
  package of its own version to apply a delta to.
- **Not built yet:** a single instance and desktop registration on Linux; Wayland without XWayland is untried; and
  Markpad has not run on a real Linux desktop.

### 12.12 Logging as built

Matt asked for the log (PRD QUAL-4) on 2026-12-09, with a way for a user to reach it and a hard ceiling on its size,
which he halved from the 5 MB first proposed. `Markpad.Adapter.Logging` was added, with `Microsoft.Extensions.Logging`
10.0.15, the line `.DependencyInjection` is on (10.0.16 exists; the two move together).

- **Where.** `Logs` in Markpad's local folder: `%LOCALAPPDATA%\Markpad\Logs` on Windows, `~/.local/share/Markpad/Logs`
  on Linux. Each file is named for the local time it was started, `markpad-20261209-143005.log`, in UTF-8.
- **Size.** A file holds one day and at most 512 KB; past either, the next entry starts a new file. Starting a file
  deletes files more than seven days old, then the oldest until the rest, with room for the new file to fill, fit in
  2.5 MB, so the folder never holds more. Files with other names in the folder are never touched. An entry is cut at
  8,000 characters. Each entry is written to disk before the call returns, so a crash keeps what led to it; the file
  is opened shared, so the user can read it while Markpad runs, and a second Markpad on Linux can add to it.
- **What is written.** Information and above; debug never. An entry is one line, with its local time, level and
  class, and the exception's lines indented under it. The user's home folder is written as `~`, with either
  separator, because its name is usually the user's. Paths of files that could not be read or saved are written
  (below `~`); document text never is.
- **Repeats.** The same entry (class, level, message template and exception type) again within a minute is counted,
  not written. When the minute is over, one line says how many times it repeated; at the quit, so do the counts still
  open.
- **A failed write** (a full disk, a folder that may not be written) stops logging for the rest of the run, quietly;
  the log never stops a save or the app.
- **What logs.** `RunLog` in the application logs each start (version, system, .NET), each quit, an error nothing
  caught (which stops Markpad) and a failed task nothing awaited. The updates adapter logs a downloaded update, the
  install at quit and a failed check; the documents adapter a file it could not read or save and a session store file
  it could not read or write; the settings adapter a settings or state file it could not read; the shell adapter a
  registration Windows refused. Each adapter registers `AddLogging()` itself, so it resolves alone in tests.
- **Report a problem…** in the window menu opens the log folder in the system's file manager, then a new issue on
  GitHub's bug form (`.github/ISSUE_TEMPLATE/bug.yml`) with the version and system filled in from the address. Markpad
  sends nothing: the user reads the log, attaches it if they choose, and submits the issue. A build from source
  reports its version as `1.0.0`; a release reports its tag.
- **Not built yet:** errors inside the document page (its scripts) are not logged, and neither are the app's own
  swallowed errors in the WebView2 and WebKit channels, which reach the user as notices. Both were built on
  2026-12-10 (section 12.20).

### 12.13 Markdown or plain text, and no split views

Matt asked for the manual switch between Markdown and plain text (PRD PLAIN-2) on 2026-12-09, and ruled out split
views, so the side view (PRD EDIT-1's toggle, EDIT-8's scroll sync) is dropped and will not be built, and so is
Ctrl+Shift+T (PRD TAB-3). No project or package was added.

- **The switch** is the last item in the status bar: `Markdown` or `Plain text`, with a tooltip that says what a click
  does. A click sets the tab's mode to plain text, or back to the mode the `openMode` setting names, through the same
  path as Ctrl+E, so the page reconfigures the editor's language in place and the tab keeps its text, cursor and
  undo history. The file is never touched. The mode is the tab's, kept in the session store, so the choice survives
  a restart; opening the file again in a new tab goes by its extension again.
- **Which files are Markdown** by extension (`.md`, `.markdown`, `.mdown`, `.mkd`) is decided in one place,
  `MarkdownFiles`, which opening a file and the tab's title share (links and embeds have `MarkdownNames`, section
  12.52). A tab drops its file's extension from the title
  only when the file is Markdown and shown as Markdown, so `notes.txt` shown as Markdown keeps its whole name.
- **`sourceSideView` is gone** from the settings, the schema and the settings window's code; it was never acted on.
  A settings file that still holds it gets the notice every unknown key gets.
- **Tried in the app:** a `.txt` file holding Markdown switched to Live Preview with the toolbar and outline, kept
  that across a restart without its file being written, and switched back.

### 12.14 Zoom

Matt asked for the editor's zoom (PRD PLAIN-4) on 2026-12-09; it also gives the rendered view's (PRD NAV-4), since one
level serves every tab and mode. No project or package was added.

- **One level for the document,** from 50% to 300% in a browser's steps (50, 67, 75, 80, 90, 100, 110, 125, 150, 175,
  200, 250, 300). Ctrl+plus and Ctrl+minus (the main keys or the number pad's), Ctrl and the mouse wheel, and Zoom in,
  Zoom out and Reset zoom in the window menu change it. The status bar shows the level when it is not 100%, and a
  click there resets it. The window's own chrome (tabs, toolbar, outline) does not zoom.
- **Ctrl+0 stays Normal text,** the formatting shortcut it already was, so NAV-4's Ctrl+0 is not bound: Reset zoom
  is in the window menu and the status bar instead.
- **The page zooms itself.** The host sends a `zoom` message and the page sets CSS `zoom` on the editor and the
  rendered view, not on the print copy, so printing and PDF stay at paper size. The heights taken from the window are
  divided by the zoom, or a zoomed editor would run past the window's bottom. WebView2's own zoom is turned off
  (`IsZoomControlEnabled`), so Ctrl+plus and the wheel never zoom the page twice; the page sends those keys and the
  wheel to the host, at most one wheel step per 100 ms so a touchpad's pinch does not race through the levels.
- **Kept in `state.json`** as `zoom`, a percentage; a missing one reads as 100% and one out of range as the nearest
  level kept. Restoring it at start is not written back.
- **Tried in the app:** Ctrl+= twice gave 125%, which came back after a restart; a click landed on the right line and
  column at that level; Read mode was zoomed too; one Ctrl and wheel notch gave 110%; the status bar's level reset it.

### 12.15 Printing plain text, and no autosave

Matt asked for printing a plain-text tab (PRD PLAIN-5) on 2026-12-10, and dropped autosave (PRD SAVE-9: saving stays
a deliberate action) and middle-click to close a tab. No project or package was added.

- **Print… and Export as PDF… take any tab.** A plain-text tab goes to the page in a `printText` message with its text
  rather than rendered HTML; the page sets it as the text of a `pre` in the print copy, so markup prints as written,
  in the editor's font and size, with long lines wrapped to the paper and tabs four wide. The copy drops GitHub's
  Markdown styles while it holds plain text, and a Markdown print puts them back. Export as HTML stays Markdown only.
- **The footer** shows the file's whole name at the left and "Page n of m" at the right, from `@page` margin boxes the
  page writes for a plain-text print. A page whose margin boxes have content prints without the browser's own footer,
  which shows the page's internal address (`https://app.markpad/document.html`); the browser's header, with the date
  and the title, stays. The file name is written into the rule as an escaped CSS string. A Markdown print has had the
  same footer since 2026-12-10, with its title, the file name without the extension, at the left.
- **`autosave` is gone** from the settings and the schema, as `sourceSideView` went (section 12.13). Unsaved work is
  kept by the session store instead (PRD SESS-2).
- **Tried in the app:** a 75-line `.txt` with markup, a tab and a long line showed in the print dialog's preview as
  its text in the editor's font, wrapped, over two pages footed with its name and "Page 1 of 2"; a Markdown tab's
  preview was unchanged. Nothing was printed. On 2026-12-10, an invented 89-line Markdown note's preview showed
  "seed-swap" and "Page 1 of 3" in each page's footer, with no address, and the browser's header kept; its PDF export
  carried the same footer on each of its three pages, in place of the browser's page numbers.

### 12.16 Copy as rich text

Matt asked for copying as rich text (PRD EXP-5) on 2026-12-10. No project or package was added.

- **Two ways in.** Copy as rich text in the document bar's ⋮ menu copies a Markdown tab whole, as Read mode renders
  it, in any mode; the host renders the tab and sends it in a `copyRichText` message. Copying a selection in Read
  mode with Ctrl+C copies that part the same way, with the elements around it (the table a few cells sit in, the
  list an item sits in). Copying in the editor still copies Markdown, and a plain-text tab has
  no menu item. The notice bar says when a whole tab was copied.
- **The page makes the copy; the host writes the clipboard.** The page answers with a `richText` message holding the
  HTML and its text, and the host writes both: as `HTML Format` beside the text on Windows, with the byte-offset
  header that format needs (`ClipboardHtml`), and as `text/html` on Linux. A selection's text goes on the clipboard at
  once, by the copy event, and the HTML joins it a moment later. The page's clipboard API would have sanitized the
  HTML, and it needs the page to have focus, which a menu in the window takes.
- **Every element carries its styles.** Pasted HTML keeps no style sheet, so the page lays the copy out in a hidden
  frame holding the page's own style rules without their dark ones, which makes the copy light whatever Windows'
  theme is, and writes each element's drawn styles into its style attribute: inherited ones where they differ from
  the parent's, a block's margins, and padding, borders and backgrounds that draw something. Colors lose their
  transparency over white, font lists lose the names only style sheets know (`-apple-system`, `ui-monospace`), and
  alignments are written by side. Classes, ids and data attributes are dropped.
- **What only Markpad shows is made portable.** A diagram becomes a PNG at twice its size, drawn in light colors as
  NAV-8's Copy image draws it; a local image is read by the page and embedded as a `data:` address, so the image host
  now answers the page's origin (`Access-Control-Allow-Origin`) and the policy has a `connect-src` for it; a remote
  image stays a link. Math becomes MathML with its TeX as `alttext`, and as TeX in the text; a task's box becomes ☑ or
  ☐; a link to the web or an email address stays a link, and one to a heading, file or note becomes its text. Icons,
  buttons, players and frames are left out.
- **The print messages moved** to `PrintMessageWriter` beside the new one, which kept `HostMessageWriter` and its
  tests under 500 lines; the tests file had passed it by 13 lines with the last commit.
- **Not tried yet:** a paste into Word or Outlook. The `HTML Format` header is checked by a test, and nothing was put
  on the real clipboard while testing.
- **Tried in the app:** with the page's messages to the host recorded instead of sent, Copy as rich text on an
  invented note with a table, a task list, a callout, math, highlighted code, a diagram and a local image gave HTML
  that a bare browser page drew as Read mode does, in light colors, with the diagram and the image embedded; two
  selections in Read mode, from a table into a nested list and from a heading to the diagram, kept their table, list
  and diagram, and gave TeX in the text.

### 12.17 Images full size

Matt asked for opening an image full size (PRD IMG-10) on 2026-12-10. No project or package was added, and the host
is unchanged: the viewer is the page's own.

- **A click opens it.** In Read mode a click on an image opens it in the viewer, and the pointer over it is a
  magnifier; an image inside a link follows the link, as before. In Live Preview a plain click still shows the
  image's source to edit, so Ctrl+click opens it, as Ctrl+click follows a link there (PRD LIVE-4). A placeholder for
  a missing image is not an image and opens nothing.
- **The viewer** (`viewer.ts`) covers the window with the picture on a dark backdrop, in both themes, and a bar of
  buttons at the bottom: zoom out, the scale (a click switches between full size and fitted), zoom in, and close. A
  picture opens at its own size when it fits the window less a margin that keeps it clear of the bar, and shrunk to
  fit when it does not. The wheel, with Ctrl or without, zooms about the pointer, a double-click on the picture
  switches between full size and fitted (or twice full size for a picture that fits), and dragging pans it, only as
  far as keeps it in view. Scales run from the fitted one to 800%. The sums are in `framing.ts`, with their tests.
- **Keys:** Escape closes; plus and minus zoom; 0 fits; 1 shows full size; the arrows pan; Tab moves among the bar's
  buttons. The viewer takes these, and the wheel, before the page sends Ctrl+plus, Ctrl+minus and Ctrl and the wheel
  to the host as the document's zoom (section 12.14), so they zoom the picture and not the document. Other
  shortcuts, such as Ctrl+W, still reach the host. The focus goes to Close when the viewer opens, and back to where
  it was when it closes.
- **It closes** with Escape, its close button, a click on the backdrop that does not drag, and when the page shows
  another tab or mode. It shows a copy of the image, so a new render under it does not disturb it, and printing hides
  it.
- **For NAV-5:** the viewer shows any element with a size, so a diagram's drawing can open in it; NAV-5 adds that,
  and the export of the picture.
- **Tried in the app:** on an invented note with a 2400 by 1200 SVG, a small one and the small one inside a link,
  Ctrl+click in Live Preview opened the large one fitted at 38%, clear of the bar, with Close focused; Ctrl and the
  wheel, the wheel, plus, 1, an arrow, 0 and a double-click zoomed and panned the picture while the document's zoom
  stayed 100%; a drag panned it, Tab cycled the buttons, Escape closed it and gave the editor back its focus, and a
  click on the backdrop closed it. In Read mode a click opened the large image and the small one, the small one at
  100%; with the page's messages recorded instead of sent, a click on the linked image sent the link and opened
  nothing; switching to Live Preview closed an open viewer.

### 12.18 Diagrams in the viewer, saved as PNG or SVG

Matt asked for the diagram viewer (PRD NAV-5) on 2026-12-10, to share his architecture diagrams as images: PNG and SVG
to start, on a transparent background. No project or package was added.

- **A diagram opens in the image viewer** (section 12.17): a click in Read mode, where the pointer over it is a
  magnifier, or Ctrl+click in Live Preview. A click that ends a selection of the diagram's text keeps the selection. The
  viewer shows a copy of the page's drawing, in the page's colors on the page's background, and zooms and pans it as it
  does an image.
- **Save PNG and Save SVG** sit on the viewer's bar for a diagram. Both draw the diagram again from its source in light
  colors, Mermaid's default theme, on a transparent background, so it reads on white documents and slides:
  - the PNG at twice the diagram's own size, at most 8192 pixels a side, as Copy image draws it (PRD NAV-8), less its
    white fill;
  - the SVG at the diagram's own size, with its labels as SVG text (`portableDrawing` in the render package, which
    turns Mermaid's `htmlLabels` off). Mermaid's usual labels are HTML in a `foreignObject`, which browsers show and
    Word, PowerPoint and Inkscape leave out. The text lays out a little differently from the screen's.
- **The page makes the file; the host saves it.** The page sends `saveDiagram` with the tab, `png` or `svg`, and the
  bytes as base64, or none when it could not draw the file. `PrintViewModel` asks where, suggesting "<document>
  diagram.png" (or `.svg`) in the document's folder, and `DocumentExporter` writes it through `IFileWriter` off the
  user-interface thread; the notice bar says it was saved and offers to open it, or says why not.
- **The window's file dialogs moved** to `Views/FilePickers.cs`, with the new one, which kept `MainWindow.axaml.cs`
  under 500 lines; the window hands each request to it.
- **Not built, by Matt's choice:** a choice of size or scale, a white or themed background, and PDF. He declined
  them on 2026-12-11 and again on 2026-12-19: Save SVG gives a drawing another program can resize, put on a
  background or turn into a PDF.
- **Tried in the app:** on an invented note with a flowchart, Ctrl+click in Live Preview and a click in Read mode
  opened it fitted at 79% with Save PNG and Save SVG on the bar. With the page's messages recorded instead of sent,
  Save PNG gave a 2305 by 380 PNG and Save SVG a 1149 by 184 SVG with no `foreignObject`, each with a clear corner
  and about 70% clear pixels, and the SVG drew its labels on white. With the messages sent, Save PNG showed the "Save
  diagram as PNG" dialog in the note's folder, suggesting "garden-plan diagram.png", and wrote the same bytes there.

### 12.19 Links to a heading in another note

Matt asked on 2026-12-10 for a link to a heading in another note to scroll to it, which section 12.7 left unbuilt. It
covers `[[Seed list#Sowing dates]]` and `[sowing dates](Seed%20list.md#sowing-dates)` alike, since both reach the
host as the same address, in Read mode and Live Preview. No project or package was added.

- **The resolved link keeps its heading.** `DocumentLink` has an `Anchor`, the percent-decoded text after the `#` of a
  link to a Markdown file, which `LinkReader` fills in.
- **The host scrolls once the headings are in.** `LinkFollower` opens the note and remembers the link; each time the
  shown tab's headings change, the window hands them to `LinkFollower.Show` (named `RevealAwaited` until the change
  below), which scrolls to the heading, as a `#heading` link does, when the shown file is the linked one and has
  headings. A Read
  mode tab has them when it is shown; a Live Preview tab is shown with none and gets them with its first map. Any
  other link followed forgets it.
- **A heading the note does not have opens the note at the top**, with no notice, as Obsidian does.
- **Not built yet:** a link to a heading in the shown note written with its own file name, such as
  `[x](Plan.md#y)` inside `Plan.md`: the tab is already shown, so no headings arrive, and the link only opens the
  note. A link to a block, `[[Note#^id]]`, opens the note at the top. Both were built the same day, below.
- **Tried in the app:** on an invented two-note vault, Ctrl+click in Live Preview on `[[Seed list#Sowing dates]]`, and
  on the same heading's Markdown link, each opened "Seed list" in a new tab with "## Sowing dates" in view, which
  before the change opened at the top. With "Seed list" already open in Read mode at the top, the wikilink selected
  its tab and scrolled the heading into view.
- **Added later on 2026-12-10: the shown note by its file name, and blocks.** `LinkFollower` now keeps what a link
  can reach in the shown tab, its headings and the blocks a `^id` names (`LinkTargets`), which the window hands it
  with each render and map, so it scrolls itself through the window's reveal rather than through the outline, whose
  `RevealAnchor` went. A link to a heading or block in the shown file, written with the file's own name, scrolls at
  once without opening the file again, and says when the file has no such anchor. The Markdown adapter lists each
  block an identifier names, with where it starts, as `Blocks` beside the outline in `RenderedDocument` and
  `LivePreviewMap` (`AnchoredBlock`, read in `OutlineReader`); a list item's identifier gives the item's start. So
  `[[Note#^id]]` opens the note at the block, even in a note with no headings, and `[[#^id]]` in Live Preview,
  which gave a notice, scrolls to the block. In Read mode a block inside a list scrolls to its list, since a reveal
  goes to the top-level block that holds the place. In an invented vault, in Live Preview, a link to `Plan.md`'s own
  heading inside `Plan.md`, `[[#^tail]]`, and `[[Seed list#^bed-a]]` each scrolled to the heading or block, the
  last in a new tab and again in an open Read mode tab, where the item went from 2960 to 508 pixels down.

### 12.20 The page's errors in the log

Matt asked on 2026-12-10 for what section 12.12 left: the document page's own errors, and the failures the host
turns into notices or recovers from by itself, now reach the log (PRD QUAL-4). No project or package was added.

- **The page reports its errors** (`errors.ts`): an error its scripts threw that nothing caught, and a promise
  rejected with nothing to catch it, each as a `pageError` message with the error's kind, such as `TypeError`, and
  at most 8 stack frames, each `at` a function and an address in the page's scripts. It never sends the error's
  message, which can quote a value from the document, so the log still holds no document text; a thrown value that
  is not an error is sent by its type only. One page load reports at most 20, so an error thrown on every frame
  cannot flood the host. The page starts reporting as its script starts, before it is ready.
- **`PageLog` writes them**, in `Pages/`, as one error entry each, such as "The document page's script failed with
  TypeError, at sowBeans (document.js:1:96); at …". The entry is written as finished text, without a template: the
  log counts an entry with the template of one written in the last minute as a repeat (section 12.12), and every
  page error would share one template, so a second, different error would only have been counted.
- **The host's own failures** are warnings through `PageLog`: a PDF WebView2 or WebKitGTK did not write, with
  WebView2's exception or WebKitGTK's `GError` message, or the two-minute wait running out; a print copy the page
  did not make within 60 seconds; and the page's process ending, after which the host loads the page again. Each
  still reaches the user as it did.
- **Left for later:** the page's errors caught by its own code, such as a diagram Mermaid cannot draw, which the
  page shows in place (logged since 2026-12-23, section 12.45). A frame points into the built, minified script;
  reading it back to the source needs the release's source maps, which are not shipped (published with each release
  since 2026-12-19, section 12.40).
- **Tried in the app:** with a TypeError thrown twice from two places, a RangeError and a string rejected with
  nothing to catch them, the log had four entries, each with its kind and place and none with the message's text.
  Crashing the page's process over CDP wrote the warning, and the page came back with the note in its tab. A PDF
  that is not written was checked by unit tests only.

### 12.21 PDF paper and margins

Matt asked on 2026-12-10 for the PDF's paper and margins, which section 12.9 left fixed, as settings rather than a
dialog at each export, with a common set of choices. No project or package was added.

- **Two settings**, in `settings.json`, its schema and the settings window's new Export as PDF row:
  - `pdfPaper`: `automatic` (the default: A4 where the region measures in metric and Letter elsewhere, as before),
    `a4`, `letter`, `legal` or `a5`;
  - `pdfMargins`: `normal` (the default, 10 mm, WebView2's own margin before the setting), `narrow` (6 mm) or `wide`
    (25 mm), the same on every side.
- **`PdfPageSetup`** (in `Bridge/`) turns the two settings into what both engines take: the paper's size in
  millimetres and its PWG name, such as `iso_a4`, and the margin. `PrintViewModel` makes it from the settings in
  effect at each export and hands it through `IDocumentPage.PrintToPdfAsync`. WebView2 takes the size and margins in
  inches; WebKitGTK takes the paper by its name, then each margin in millimetres (`gtk_page_setup_set_*_margin`).
- **The settings window shows paper and margins on one row**, so it still fits the screen it was tried on, 816
  pixels high; on two rows its title bar went above the screen. The automatic paper reads "A4 or Letter", with a
  tooltip that says which.
- **Printing is unchanged:** the print dialog has its own paper and margins.
- **Not built yet:** custom margins, and other papers (built on 2026-12-19, section 12.39). The Linux PDF was not
  tried; it builds and its calls follow GTK's documentation.
- **Tried in the app:** with Legal and Wide chosen in the settings window, which saved `"pdfPaper": "legal"` and
  `"pdfMargins": "wide"`, Export as PDF wrote a 612 by 1008 point PDF (US Legal), its text starting 69.7 points from
  the left edge, where 25 mm is 70.9. Matt's own `settings.json` was copied before the check and put back after it,
  byte for byte.

### 12.22 Focus after a tab click, and hidden folders in Open

Spike 2's checks by hand (section 4.3) found two gaps on 2026-12-11, and Matt asked for both to be fixed. No project
or package was added.

- **A click on a tab moves the focus into the page,** as Ctrl+Tab already did, so typing goes to the document. The
  window's handler for a release on the tab strip calls `DocumentView.FocusPage`. A right click, which opens the
  tab's menu, and a click on a tab's close button leave the focus where it is.
- **Open shows Windows' own dialog on Windows,** with `FOS_FORCESHOWHIDDEN` set, so hidden files and folders show
  whatever File Explorer's setting is. `IOpenDialog` in `Adapter.Shell` creates `FileOpenDialog` through COM, offers
  Markdown and all files, as before, and allows only one existing file on disk. The window hands it its own handle,
  so the dialog stays over it. If the dialog cannot be made, the adapter logs a warning and the window shows
  Avalonia's dialog instead; Linux and the other dialogs (Save As, the exports, Insert image) still use Avalonia's.
- **Tested:** unit tests cover the dialog's options and its results; the dialog itself needs a screen.
- **Tried in the app:** after a click on another tab, a letter typed went into that tab's note. In the Open dialog,
  drive C: listed `ProgramData`, `Users` listed `Default`, and the user's folder listed `AppData`, all hidden; a note
  in a folder with the hidden attribute opened in a new tab, and Cancel closed the dialog with no file and no second
  dialog.
- **Not built yet:** hidden items in the Save As dialog, which Windows shows by File Explorer's setting. Built later
  the same day, for every save dialog (section 12.24).

### 12.23 Previews of linked notes

Section 12.7 left hover previews of links unbuilt, and Matt asked for them on 2026-12-11. The PRD has no requirement
for them; they follow Obsidian's page preview. No project or package was added.

- **When a preview shows:** in Read mode, after the pointer rests on a link for 400 ms; in Live Preview and Source,
  only while Ctrl is held, as Ctrl+click follows a link there, so the pointer resting on text being edited shows
  nothing. The page sees Ctrl go down only while it has the keyboard, so it also reads Ctrl from the pointer's moves,
  and the window sends `ctrl` messages when Ctrl goes down or up while its own controls have the keyboard.
  Anchors in the same document and addresses with a scheme, such as `https:`, are never asked about.
- **What has one:** a link the shown tab's newest render or map resolved to a Markdown note (`LinkKind.Document`), a
  Markdown link or a wikilink alike. A web link, another file, or a note not found gets none, and nothing shows.
- **The bridge:** the page sends `previewLink` with the address and a request number; the host answers
  `linkPreview` with the same number, the note's name, the anchor and the HTML, or an empty body for none. The page
  shows only the answer to its newest request, and only while the pointer is still on the link.
- **The text:** `INoteReader` in `Orchestrator.Workspace` reads the note from the tab that holds it, unsaved changes
  and all, or else from disk, and refuses a note over 1,048,576 characters, where a note embed stops. The
  application's `LinkPreviewer` renders it from the note's own location, so its images and links resolve from its
  folder, and its images are served through the same image tokens as the shown document's.
- **The popup:** at most 480 by 360 pixels, under the link or above it when there is more room, inside the window.
  It shows the note's name, which opens the note when clicked, over the note as Read mode renders it, math and
  diagrams drawn, scrolled to the heading or block the link names. The note's text follows the document's zoom. It
  closes when the pointer has been off both the link and the popup for 300 ms, on a click outside it, a key, a
  scroll of the document, the window losing focus, or another tab showing. Scrolling inside it keeps it open.
- **Room made:** `DocumentView` was at the 500-line ceiling, so the WebView's three policies (its profile folder,
  navigation and new windows) moved unchanged to `Pages/PagePolicy.cs`. `MainWindowViewModel` stays at 498 lines;
  the previewer is a window part of its own and reads the shown tab's links through a function.
- **Tested:** unit tests cover the note reader, the previewer's answers, both bridge messages, which addresses the
  page asks about, and where the popup goes.
- **Tried in the app** on invented notes: in Live Preview a plain hover showed nothing and Ctrl showed the preview;
  a wikilink to `#Beans` opened scrolled to the heading with its math drawn; a web link and a missing note showed
  nothing; in Read mode a plain hover showed it, it stayed open while scrolled, and its title opened the note in a
  new tab.
- **The note's own links are followed** (built later the same day). Their addresses lead from the linked note, so a
  click on one closes the popup and sends `linkActivated` with `preview`, the number of the request the popup
  answered. `LinkPreviewer` keeps the links of the newest preview it answered, as the linked note's render resolved
  them, with an anchor alone, such as `#storage`, turned into a link to that heading in the linked note; the window
  follows the click among those, through `LinkFollower` as any link. A click that names an older preview is followed
  among none. A link to the shown note scrolls it, and a web link opens in the browser, as from the document.
- **Tried in the app** on invented notes: in Read mode, a click on `[[Beds]]` in the preview of a note that links to
  it, where the shown note does not, opened `Beds.md` in a new tab; a click on `[storage](#storage)` opened the
  previewed note with the cursor on its Storage heading; and the shown note's own link still opened its note at the
  heading it names.
- **Ctrl with the pointer still** (built later the same day). When a control of the window, such as the block style
  list, had the keyboard, Ctrl pressed over a link showed nothing until the pointer moved, since the page never saw
  the key. The window now passes Ctrl going down and up to the page as a `ctrl` message, which the page treats as its
  own key; with the page focused it already worked, and a repeated Ctrl changes nothing. Tried in the app: after the
  block style list took the keyboard, Ctrl held over a still pointer on a link in Live Preview showed the preview, and
  with the page focused it still did, while a plain hover showed nothing.
- **Not built yet:** a preview of a heading in the same document; and previews inside a preview. Both were built
  on 2026-12-19, section 12.38.

### 12.24 Hidden folders in the save dialogs

Section 12.22 left the Save As dialog showing hidden items only by File Explorer's setting, and Matt asked on
2026-12-11 for every save dialog to show them, as Open does. No project or package was added.

- **Every save dialog is Windows' own on Windows,** with `FOS_FORCESHOWHIDDEN` set: Save As, Export as HTML, Export
  as PDF, and saving a diagram as PNG or SVG. `ISaveDialog` in `Adapter.Shell` creates `FileSaveDialog` through COM
  and takes a `SaveDialogRequest`: the title, the file types, the name suggested, the folder it opens in, and the
  extension added to a name typed without one. It asks before replacing a file, and hands back the file and the type
  chosen, so Export as HTML still tells a single file from one with a folder.
- **The window describes each dialog once,** as Avalonia's save options. `FilePickers` hands them to
  `WindowsSavePicker`, which turns them into a request and the answer back into Avalonia's file type. If the dialog
  cannot be made, the adapter logs a warning and the window shows Avalonia's dialog with the same options, as on
  Linux, where nothing changed.
- **Tested:** unit tests cover the dialog's options, the file type it reads back, and how the window's options become
  a request and the answer comes back; the dialog itself needs a screen.
- **Tried in the app** on invented notes: Save As opened in the note's folder with its name suggested and listed a
  folder with the hidden attribute, and the note saved into it; Export as HTML, with "Web page, with a folder"
  chosen, wrote the page and its folder there; and a cancelled Export as PDF closed with no file and no second
  dialog. Saving a diagram goes through the same code and was not tried by hand.
- **Insert image too** (built later the same day, at Matt's request). `IOpenDialog` now takes an
  `OpenDialogRequest`: the title, the file types and the folder it opens in, so Open and Insert image share it, and
  the file type both dialogs use is `DialogFileType`. `FilePickers` holds both of Windows' dialogs and shows Open and
  Insert image through `WindowsPickers` as it shows the save dialogs, so the window no longer handles Open itself.
  Tried in the app: Insert image opened in the note's folder, listed the folder with the hidden attribute, and an
  image chosen in it went into the note; Open still showed Windows' dialog with Markdown offered first, and its
  Cancel closed it with no second dialog. Every file dialog Markpad shows on Windows now shows hidden items.

### 12.25 TOML front matter

Matt asked on 2026-12-11 for TOML front matter between `+++` lines, as Hugo and Zola write it, beside YAML between
`---` lines (PRD GFM-8). It is the first piece of YAML and TOML support; editing `.yml`, `.yaml` and `.toml` files
comes next. `Adapter.Markdown` now references Tomlyn 2.11.2 (BSD-2-Clause, by Markdig's author).

- **Parsing.** `TomlFrontMatterParser` opens a `TomlFrontMatterBlock` only on the document's first line, and only when
  a later `+++` line closes it, so a lone `+++` stays text, as Markdig leaves an unclosed `---`. It runs before the
  list parser, which would otherwise read the `+` as a list marker. The block renders nothing in place.
- **One path for both formats.** `FrontMatterBlocks` finds either kind of block, and every place that handled YAML's
  block handles both: the properties table in Read mode and the Live Preview widget, embeds (which leave front matter
  out) and the source offsets. `PropertiesSectionWriter` reads YAML with `YamlFrontMatterReader` (renamed from
  `FrontMatterReader`) and TOML with `TomlFrontMatterReader`. Front matter that cannot be read shows as its source,
  highlighted as `toml` or `yaml`.
- **Reading TOML.** Tomlyn's syntax parser checks the text first, since its document model quietly keeps the last of
  two values for one key. The model is read after that, because it merges a table whose keys come under two headers,
  which Tomlyn's event stream reports as the same key twice. Strings show without quotes; numbers, booleans and dates
  as TOML writes them, so `0xff` shows as `255`; a table, or a table inside an array, as inline TOML such as
  `{ name = "Sample Gardener" }`. Tomlyn stops at 64 levels of nesting with an exception, so deep front matter shows
  as its source and cannot overflow the stack, as `YamlFrontMatterReader` already guards against for YAML.
- **Tested:** unit tests cover the reader, the fence rules, line endings and embeds, and two golden fixtures,
  `front-matter-toml` and `front-matter-toml-invalid`, cover Read mode's HTML and the Live Preview map.
- **Tried in the app** on an invented Hugo post: Live Preview and Read mode both showed the properties table, with
  the cursor in the block showing its source, and broken TOML showed as highlighted source above the body.

### 12.26 YAML and TOML files

Matt asked on 2026-12-11 for `.yml`, `.yaml` and `.toml` files to open with their syntax colored, the second piece of
YAML and TOML support after section 12.25 (PRD PLAIN-6). They had opened as plain text. `src/web/document` now pins
`@codemirror/lang-yaml` 6.1.3 and `@codemirror/legacy-modes` 6.5.5, both MIT; the lockfile adds `@lezer/yaml` 1.0.4
(MIT) under the first. No project or NuGet package was added.

- **Two new modes.** `TabMode` and `PageMode` gain `Yaml` and `Toml`, which the page calls `yaml` and `toml`, and the
  session file keeps by those names. A data file opens in its own mode; `.json` stays plain text, on hold.
- **Never Markdown.** `DocumentKinds` in the Application says which modes are Markdown (Live Preview, Source and
  Read) and so read, export, print as rendered and take the formatting toolbar. Everything that asked "not plain
  text" now asks that, so a data file prints as its text, as plain text does, and Ctrl+E and Ctrl+Shift+E do nothing.
  The status bar's switch moves a tab between plain text and its file's own kind: YAML or TOML for a data file,
  Markdown for any other file and for an untitled tab, so a `.yaml` file is never offered as Markdown.
- **The page.** `syntax.ts` gives each mode its language: `lang-yaml`'s parser, and TOML through CodeMirror 5's mode
  run by `StreamLanguage`, both colored with the default highlight style that Source mode uses. YAML's indent unit is
  set to two spaces; Tab indents by the unit, so YAML is indented with spaces only. The Markdown tools (formatting,
  pasted and dropped images, links, completion, the slash menu) are not in either mode, and the editor refuses a
  formatting command or an insert the host sends for a tab that is not Markdown.
- **Dialogs and Windows.** Open and Save As list YAML (`*.yml;*.yaml`) and TOML (`*.toml`) after Markdown. The shell
  registration adds the three extensions to "Open with" under `Markpad.Text`, and not to the capabilities, so Default
  apps never offers Markpad for them. Registration runs after each install and update, so an installed copy gains
  them with its next update.
- **Save As follows the new file's kind.** `TabSaver` asks `DocumentKinds.SavedAsModeOf` after a Save As: a tab
  whose file keeps its kind keeps its mode, so a switch the user made holds; a Markdown tab saved as Markdown keeps
  Read, Source or Live Preview; any other tab shows as the new file opens, so `.md` saved as `.yaml` shows as YAML,
  and back as Markdown in the `openMode` setting's mode. An untitled Markdown tab saved as `.txt` now shows as plain
  text, as the file would open, where before it stayed Markdown.
- **Not built:** JSON coloring is on hold.
- **Tested:** unit tests for `DocumentKinds`, the tab's switch, the page's mode names and the "Open with" entries;
  Vitest for the languages, which mode counts as Markdown, and YAML's indent.
- **Tried in the app** on the invented samples: each opened colored with YAML or TOML in the status bar and no read
  button or toolbar; the switch went TOML, Plain text, TOML; Tab in YAML added two spaces; Ctrl+E did nothing. An
  invented note in Live Preview, saved as `.yaml`, showed as YAML, and saved again as `.md` showed in Live Preview.

### 12.27 Syntax problems in YAML and TOML files

Matt asked on 2026-12-11, after editing a YAML list item into an invalid indent, for the editor to show syntax
problems (PRD PLAIN-7). The editor never refuses a keystroke or a save: text is invalid at most moments while it is
typed. It underlines each problem, marks its line in the gutter, shows the parser's message on hover, and counts the
problems in the status bar. `src/web/document` now pins `@codemirror/lint` 6.9.8 (MIT), which the lockfile already held
under `codemirror`. No NuGet package or project was added.

- **The host checks, with the front matter parsers.** `ISyntaxChecker` in `Adapter.Markdown` runs YamlDotNet's event
  parser or Tomlyn's syntax parser with validation, so a file and the same text as a note's front matter are judged
  alike. The adapter already owned both parsers for front matter, which is why the checker lives there rather than in
  an adapter of its own. YamlDotNet throws at its first problem, so YAML shows one at a time; Tomlyn reports each
  broken line, listed once (it repeats one error per unclosed bracket) and at most 100, and finds a key given twice
  only once the rest parses. Its depth limit of 64 throws with no place, which shows on the first line. A problem
  that names only a place covers the rest of its line, so its underline can be seen. YamlDotNet's message loses the
  `(Line: …)` prefix the underline already shows.
- **When.** `SyntaxPresenter` follows the selected tab, as the status bar does: it checks at once when a tab is
  selected or the page starts again, and 300 ms after the tab's text or mode last changed. The check runs off the
  user-interface thread, and a check a newer change overtook is dropped. It sits in `WindowParts` and reports to the
  status bar through a callback, so `MainWindowViewModel` gained one line and is at exactly 500.
- **The page.** A `problems` message carries the version the text had. `TabProblems` keeps each tab's newest list,
  and the editor applies it to the shown tab when the tab holds that version and has no edits waiting; it applies it
  again whenever the tab is shown, so a tab handed its text again after a restart gets its underlines back. A YAML or
  TOML tab always takes the list, even an empty one: deleting an underlined range drops the underline but not its
  gutter marker, which only a new list clears. Plain text and Markdown never take the lint state on. The gutter is
  part of the YAML and TOML languages, so it goes when the switch shows the tab as plain text. To make room in
  `editor.ts` (499 lines), each mode's language moved to `modeLanguage` in `syntax.ts`.
- **Not built:** a save warning; a schema check of what a file holds. The list of problems and F8 came later (section
  12.43).
- **Tested:** unit tests for the checker (valid text, a misindented list, broken TOML lines, a key given twice,
  text broken at its end, nesting 20,000 deep, the limit), the presenter, the status bar's count and the message;
  Vitest for `TabProblems`.
- **Tried in the app** on the invented samples: taking two spaces off `packets: 1` in `seed-order.yml` underlined the
  line, marked it, counted "1 problem" and showed YamlDotNet's message on hover, and putting them back cleared it;
  a broken TOML line did the same; switching to plain text and back hid and restored the problem. The first trial
  left a TOML gutter marker after an undo, which the always-apply rule above fixed.
- **Seen in passing, not this change:** with a session that already holds two files, starting Markpad with the same
  two files on the command line can show the first file's text under the second file's tab until another tab is
  selected. The last commit's build did it on four starts out of four, so it predates this work.

### 12.28 The wrong text after a start with files already open

The fault seen in passing in section 12.27, fixed on 2026-12-12. With a session that holds two files, starting
Markpad with the same two files on the command line could leave the first file's text in the editor while the tab
strip, the title bar and the status bar all said the second. Selecting another tab and coming back put it right.

- **Why.** The start restores the session, selects its tab, and then opens each command-line file, which selects
  that file's tab, already open. Each selection starts a show. `TabPresenter.PresentAsync` hands the page a tab's
  text and waits for it to arrive before it sends `select`, and until the page has started every message waits for
  it. So the first file's show sent `load` and waited; the second file's show, whose text the page was already
  taking, sent `select` at once; and when the page started, the first show's `select` went last. The page showed
  the first file. Once the page has started this could still happen, more rarely, whenever a new tab is selected
  and another tab is selected before its text arrives.
- **The fix.** `TabPresenter` remembers the tab presented last, and a show whose text arrives after another tab was
  presented sends no `select`; its tab is no longer the selected one, which `MainWindowViewModel.ShowAsync` already
  checks next. Nothing changed in `MainWindowViewModel`, which stays at 500 lines.
- **Tested:** `TabPresenterTests` holds the page's `load` back while a newer tab is presented, as the start does,
  and checks that the newer tab is selected last; it failed before the fix. A second test checks that a slow `load`
  with nothing newer still selects its tab. `RecordingPage` now records selections and can hold loads back.
- **Tried in the app** with the debug build isolated, on two invented notes: the last commit's build showed the
  first note's text under the second's tab on three starts out of three; with the fix the editor held the second
  note's text on four starts out of four.

### 12.29 Properties drawn as Obsidian draws them

Matt asked on 2026-12-12 for the properties block to look as Obsidian's does in Live Preview (PRD GFM-8). It is
drawn, not edited: Obsidian also edits each property by its type, which is not built yet. No package or project was
added.

- **Types.** `DocumentProperty` now has a `Kind`, a `PropertyKind`: Obsidian's Text, List, Number, Checkbox, Date
  and Date & time. `PropertyKinds` detects it as Obsidian's Automatic type does. A YAML list is a list, whatever it
  holds; an untagged plain YAML scalar is a checkbox when it is `true` or `false` (in YAML 1.2's three spellings), a
  number when it is a decimal number, a date when it is a real `yyyy-MM-dd` date, and a date and time when such a
  date is followed by a time; anything quoted or tagged is text. TOML's values carry their types, which are taken
  as they are; a time of day with no date is text. A nested mapping or table stays text, shown as its source.
- **HTML.** The section is still a `<details>` holding a table, so copying, export and print keep a plain table. Each
  row carries `data-property-kind`. `true` or `false` is a read-only checkbox, which the sanitizer already allows
  for task lists, and a value or list with nothing in it shows the word Empty.
- **Style.** `render.css` draws the rest, so Read mode, Live Preview, print and HTML export all take it: no grid or
  stripes, the name muted beside a 16-pixel icon for its type, a list's items as pills, and the checkbox drawn
  rather than native, since Chromium greys out a disabled one. The icons are drawn for Markpad (lines, a list, a
  hash, a ticked box, a calendar, a clock) and used as CSS masks, so they take the name's color in light and dark.
  GitHub's print sheet defines none of its color variables, so each color falls back to its light value there.
- **Not built:** editing a property in the block (Obsidian's pills with their remove buttons, Add property, the
  property menu with its type choice and Remove), and dates shown in the system's own format; a date shows as
  written.
- **Tested:** unit tests for the detection in both readers, including dates that do not exist and times out of
  range, and for the checkbox and Empty; the golden fixtures `front-matter` and `front-matter-toml` now carry each
  row's type.
- **Tried in the app** with the debug build isolated, on an invented note with one property of each type: Live
  Preview drew each row with its icon, the lists as pills, a ticked and an unticked box, Empty, and a nested
  mapping as text, in light and in emulated dark colors, and with the cursor inside the block it showed the source.
  Under emulated print media the pills, the names and the ticked box took the light fallbacks. Read mode was not
  opened; it uses the same HTML and the same rules.

### 12.30 Editing properties in Live Preview: where each is written

Matt asked on 2026-12-12 for the properties block to be edited in place, each property by its type, as Obsidian does
(section 12.29). It is built in four steps, one commit each:

- **A.** The host writes into the Live Preview block where each property is written. Nothing visible changes.
  Built on 2026-12-12; the rest of this section records it.
- **B.** The page edits a single value in place by its type: text and numbers in a box, checkboxes by a click,
  dates and times with the browser's pickers. A small writer on the page quotes YAML text that would otherwise read
  as another type; TOML text is always quoted. Built on 2026-12-12; see "Step B" below.
- **C.** List items, removed by a pill's x and added by typing after the last pill; Add property; Remove; renaming
  a property by clicking its name. Built on 2026-12-12; see "Step C" below.
- **D.** Property type in the menu on a property's icon, which step C built with Remove alone. Built on
  2026-12-12; see "Step D" below.

Matt's decisions, 2026-12-12: **Read mode stays a view**, since it is drawn HTML, not the editor; editing is in Live
Preview only. **Changing a type rewrites the value**, so the file itself says the type, as `"12"` for text or a
one-item list; a change the value cannot hold, such as a number from `abc`, is not offered. Obsidian keeps types for
a whole vault in `.obsidian/types.json`, which Markpad does not read; that could come later. **Cut, Copy and Paste**
are left out of the property menu.

The page makes each edit as one CodeMirror change, as a task's checkbox does (PRD LIVE-4), so it reaches the host as
ordinary edits, joins undo, and a new map follows. Only the range an edit covers is written again: comments, order and
quoting elsewhere stay as written. Before an edit the page checks that the text still matches the block it shows,
and drops the edit while a newer map is on its way.

- **Places.** `YamlFrontMatterReader.ReadPlaced` and `TomlFrontMatterReader.ReadPlaced` read the properties with a
  `PropertyPlaces` for each, as offsets into the front matter text: the name, with its quotes; the whole lines, each
  with its newline, so removing them removes the property cleanly; the value when it can be edited as one; and for
  a list its style, each item, and for dashed lines each one-line item's line, the prefix such as `"  - "` and where
  a new item goes. A new property goes after the last one: before the closing fence for YAML, and for TOML after the
  last top-level key, before any table. Session text never holds `\r`, so an offset into the front matter text is
  an offset into the document from the first content line, and the last line's newline is the one before the
  closing fence.
- **What is placed.** A YAML value is editable when it is a plain or quoted scalar on one line, with no tag or
  anchor; an empty value is an empty range after the colon, where the page will add a space. A mapping in braces,
  `{a: 1}`, is read but not placed, since no line can go inside it. A TOML key is placed when it is written once on
  its own line with no dots; its value is editable when it is a one-line string, a number, a boolean or a date, and
  an array is a bracketed list, written again whole. A table under a `[header]` or built from dotted keys is shown
  only. `TomlPlacesReader` reads the places from Tomlyn's syntax tree, whose spans end on their last character.
- **HTML.** `PropertiesSectionWriter.WritePlaced`, which Live Preview uses, writes them as `data-` attributes,
  offsets from the block's opening fence (`PropertyPlacesWriter` lists them); `Write`, for Read mode and export,
  leaves them out, so an exported file carries none. The sanitizer keeps `data-` attributes.
- **Tested:** unit tests for both readers' places (dashed and bracketed lists, the last property, an empty value,
  values only the source can show, a mapping in braces, dotted keys and tables, a quoted key, a nested array, a
  TOML file with only a table), each read back against the text; the golden Live Preview maps `front-matter` and
  `front-matter-toml` carry the attributes, checked by hand against their text. The app was not tried: nothing
  shows.

**Step B, single values (2026-12-12).**

- **Clicks.** `preview.ts`'s block widget hands its element to `prepareProperties` in `properties.ts` when it is
  built. In each placed row with an editable value that is not a list, the value's cell takes
  `markpad-property-editable`, and the widget's `ignoreEvent` leaves every event inside such a cell to the listeners
  there, so CodeMirror neither moves the cursor into the source nor takes the keys typed in a box. A click anywhere
  else in the block (the heading, a name, a list, a value only its source can show) still shows the source.
- **Editing.** A press on a value opens a box in its place, holding the value: a date picker for a date, a
  date-and-time picker for a date and time with no zone (the picker cannot show a zone, so such a value gets a text
  box), and a text box otherwise. Enter or leaving the box writes the value; Escape puts it back. A value that is not
  one of the property's type, such as `lots` for a number, keeps the box open on Enter, marked invalid, and is put
  back when the box loses focus. A checkbox is enabled, and its change writes the other value, spelled as the old one
  was (`True` becomes `False`). The cell shows the new value at once, until the new map, 80 ms after the edit,
  redraws the block.
- **Writing.** `propertyValues.ts` writes the value. YAML text stays plain unless YAML would read it differently: it
  is quoted when it looks like a boolean in YAML 1.1 or 1.2 (`yes`, `No`, `true`), `null` or `~`, a number, a date or
  a date and time; when it starts with an indicator such as `-`, `[`, `*` or a quote; when it holds `: ` or ` #`,
  ends with `:`, has spaces at either end or holds a control character. TOML text is always a basic string. Numbers
  are checked against the reader's pattern, TOML's stricter for leading zeros. TOML gets seconds on a time the
  picker gives without them. Emptying a YAML value removes it and the spaces before it, leaving `key:`; filling an
  empty one puts a space after the colon. TOML has no empty value, so an empty number or date is refused there.
- **Out-of-date blocks.** The host now also writes `data-content-range` and `data-content-hash`, a 32-bit FNV-1a
  hash of the front matter's text, which C# and the page compute the same way. Before each edit the page hashes
  the text at the range, measured from where the block is now; if it differs, as it does for the 80 ms after an edit
  or after typing in the source, the edit is dropped and the cell shows the old value.
- **Not built:** list items, Add property, Remove and Rename (step C) and the type menu (step D). Tab between
  boxes came later; see "After step D" below.
- **Tested:** Vitest for the writer (plain and quoted YAML, TOML strings, numbers, dates and times, toggling,
  the hash against FNV-1a's known value) and for the change against an editor state (a value written in place, an
  empty value filled and a value emptied, an out-of-date block); a unit test pins the host's hash to the same value.
  The golden Live Preview maps carry the range and hash; the YAML fixture's hash was recomputed independently.
- **Tried in the app** with the debug build isolated, on an invented note, with real mouse and key events through
  CDP: a text value that needed quotes was written `"Brainstorming: standards"`; the checkbox wrote `false`; `lots`
  kept the number's box open and `15` was written; Escape left a date alone; the empty `summary:` became
  `summary: Sorted by votes`; Ctrl+Z took that out again; the date-and-time value opened in the picker in Windows'
  own format; and a click on a name showed the source. Each time the block redrew from the new map.

**Step C, lists, names, Add and Remove (2026-12-12).**

- **A change of plan.** Remove was to come with the type menu in step D. It is in the icon's menu now, built with
  Remove alone, so step D only adds Property type to it.
- **Files.** What the files share (the block, its ranges and hash, the editable class, the box to open after a
  redraw) moved from `properties.ts` to `propertyBlock.ts`. `propertyEdits.ts` builds each change, pure and tested;
  `propertyLists.ts` runs the pills and the add box, and `propertyControls.ts` the names, the menu and Add property.
- **Lists.** Each item the host placed has an x: in a list of lines it deletes the item's line; in brackets the list
  is written again without it, only when every item is a single value. A click on the list's empty space opens a box
  after the pills: Enter adds the item and opens the box again once the block is redrawn, so items can be typed one
  after another; Backspace in the empty box removes the last item; leaving the box with text adds it; Escape drops
  it. A new item in a list of lines goes on a line after the last, with the list's own prefix; in brackets the list
  is written again. A list written again in brackets goes on one line and drops comments inside it (no longer so;
  see "After step D" below). YAML items are
  written as values are (section "Step B"), and in brackets also quoted when they hold a comma, a bracket or a brace;
  TOML items are strings.
- **Names.** A click on a name opens a box in its place; Enter or leaving it writes the new name, Escape puts it back,
  and an empty name or one another property has keeps the box open, marked invalid. A YAML name is written as YAML
  text; a TOML name is bare when it is letters, digits, `_` and `-`, and quoted otherwise.
- **The menu.** On a placed row the type's icon is a button, drawn with the same mask, which opens a small menu
  under it; the menu closes on Escape or when focus leaves it. Remove deletes the property's lines.
- **Add property.** A row at the block's foot opens a box for a name; the property is written where the host says a
  new one goes, `key:` in YAML and `key = ""` in TOML, which has no empty value, and its value's box opens once the
  block is redrawn. YAML front matter written as a mapping in braces gets no Add property: the host now leaves
  `FrontMatterReading.InsertAt` out for it, and with it `data-insert-at`.
- **Reopening.** A box to open again is noted per editor with the property's name; the next redraw that has that
  row opens it, and a note older than 2 seconds is dropped.
- **Look.** Live Preview's block keeps 32 pixels below Add property before the document (Matt, 2026-12-12), as
  padding, since a margin falls outside the widget.
- **Still shows the source:** a click on the heading, on a row the host did not place, or on a value only its source
  can show. Each edit is one change with `userEvent: 'input.property'`, so Ctrl+Z takes it out.
- **Tested:** Vitest for each change (an item removed and added in a list of lines and in brackets, YAML and TOML,
  an empty list, a nested item that blocks a rewrite, renames with quoting, a name already used, Add property in YAML
  and before a TOML table, Remove, and an out-of-date block) and for YAML text in brackets; a unit test that braces
  give no place for a new property.
- **Tried in the app** with the debug build isolated, on invented notes, with real mouse and key events through CDP:
  an x took `vegetables` out of a YAML list in brackets; `leeks` and then `12` (written `"12"`) went into a dashed list
  with the box reopening each time, and Backspace took `12` out again; `title` renamed to `heading`, and a rename to
  `draft` stayed open, marked invalid; Add property wrote `summary:` and opened its value, which took
  `"Swapped: on Saturday"`; `herbs, dried` went into brackets quoted. In TOML, `sown on` was written quoted, a rename
  and an item worked, the menu's Remove took a property out, and Ctrl+Z put it back. Braced YAML showed no Add
  property. The trial found two faults, now fixed: the open menu's text was read as part of the property's name, and
  removing the focused menu fired its focusout during the removal.

**Step D, the property's type (2026-12-12).**

- **The menu.** The icon's menu now holds Property type, which opens a submenu beside it (on a hover, a click, Enter
  or the right arrow), then a line and Remove in red. The submenu lists Text, List, Number, Checkbox, Date and Date &
  time, with the property's own ticked; choosing it only closes the menu. A type the value cannot hold is shown but
  unavailable. The up and down arrows move within a menu, the left arrow and Escape leave the submenu, and a press
  anywhere in the menu keeps focus where it is, so a press on an unavailable type leaves the menu open.
  `propertyMenu.ts` holds the menu; `propertyControls.ts` fills it.
- **Rewriting** (`propertyTypes.ts`, pure and tested), per Matt's decision that the file itself says the type:
  - to Text: the value as text, quoted in YAML when it would read as another type (`12` becomes `"12"`, `true`
    becomes `"true"`), and a TOML string;
  - to Number, Date or Date & time: only when the value as shown is one, written plain (`"12"` becomes `12`); an
    empty value is not offered, since it would still read as empty text;
  - to Checkbox: from `true` or `false` in any case, and from an empty value, which becomes `false`;
  - to List: a one-item list of the value as text, dashed in YAML and in brackets in TOML; an empty value becomes
    `[]`;
  - from a List: only when it has one item or none, and each is one value; the item becomes the value, as the type
    writes it, and an empty list becomes an empty YAML value or a TOML `""`.

  A change between single values writes the value's range alone, as the value box does. A change to or from a list
  writes the property's lines again, keeping the name as written, so a comment on those lines is dropped (no longer
  so; see "After step D" below).
- **Not built:** Obsidian's types for a whole vault (`.obsidian/types.json`), so a type the value cannot show, such as
  a number with no value, cannot be set. The menu's icons came later; see "After step D" below.
- **Tested:** Vitest for each change (to and from text in YAML and TOML, unquoting, seconds added in TOML, types a
  value cannot hold, an empty value, to and from a list, a list of two, an item only its source can show, the
  property's own type, and an out-of-date block).
- **Tried in the app** with the debug build isolated, on invented notes, with real mouse and key events through CDP:
  in YAML `count: "12"` became `12`, a one-item dashed list became `crops: carrots`, an empty `summary:` became
  `false`, `draft: true` became `"true"`; a list of two and a nested mapping offered no type but their own. In TOML
  `count = 12` became `"12"`, a date in quotes became a date, the keyboard opened the submenu and made `count` a list
  (`["12"]`), choosing the own type closed the menu, and Ctrl+Z took the last change out. No page errors.

**After step D: Tab, dates, comments and icons (2026-12-12).** Matt asked for the gaps left after step D to be
closed before a release.

- **Tab.** In a value's box, Tab and Shift+Tab write the value, as Enter does, and open the next or the previous
  row's box; in a list's add box they add what is typed first. Tab reaches each single value but a checkbox, and each
  list that takes items, whose add box opens; past the last or the first, focus goes back to the editor. When the box
  wrote an edit, the next box opens once the new map has redrawn the block, as Enter's reopening does. A value that
  is not one of its type keeps the box open, as Enter does.
- **Dates.** The render package's `draw` now writes each date, and each date and time with no zone, with the
  browser's date formatter (`dates.ts`), with the year in full and the hour as the locale writes it: `3/14/2026` and
  `3/14/2026, 9:30 AM` in English (United States), `14/03/2026, 09:30` in English (United Kingdom). WebView2 takes its
  locale from Windows' display language, so a regional format set apart from the language in Windows' settings is
  not followed; Avalonia's WebView does not expose WebView2's script locale. The value as written stays in
  `data-value` and in the tooltip, and Live Preview's boxes and type changes read it there. Read mode, Live Preview
  and printing draw dates this way; exported HTML, which runs no `draw`, keeps them as written. A first try drew each
  date as a read-only date field, which showed `03/14/2026` and made its row taller, and was dropped.
- **Comments kept.** No edit writes a property's lines or a whole list again any more:
  - removing an item in brackets takes the item and the comma that parts it from the next, or from the one before
    when it is the last; an item on a line of its own goes with its line and a comment on it;
  - adding an item in brackets puts it after the last, after a comma, or on a line of its own with the last item's
    indent when that has one, adding a comma after the last item if it has none;
  - a value made a list is written in the value's place, in brackets, or dashed on the next line in YAML, so a
    comment after it follows the item;
  - a list made a single value puts the value in the brackets' place, with any comments inside the brackets after
    it; a dashed list's one item goes after the colon, and its line goes, with its comment moved after the value when
    the key's line has none.
- **Icons.** Each type in the menu shows the icon the block draws beside a name. `render.css` now sets each icon on
  whatever carries `data-property-kind`, the row or the menu's item, rather than on rows alone.
- **Tested:** Vitest for the date formatter in three locales and the values it leaves alone, and for each change
  that keeps comments (an inline item removed last, items on lines of their own removed and added with and without a
  trailing comma, a type change with a comment after the value, inside brackets and on a dashed item).
- **Tried in the app** with the debug build isolated, on an invented note, with real mouse and key events through
  CDP: dates showed `3/14/2026` and `3/14/2026, 9:30 AM`, matching Windows' `M/d/yyyy` and `h:mm tt` there, and the
  date's box still opened on `2026-03-14`; Tab went from title to the date, the date and time, and the number, whose
  new value was written as `count: 15 # rows`, then to the tags' add box after the redraw, and Shift+Tab went back;
  removing `beets` and adding `leeks` in a list on several lines kept `# early`; removing `herbs` kept `# beds`; and
  a dashed list with comments became `crops: carrots # sown in March`. The menu showed each type's icon. No page
  errors.

### 12.31 Spell checking in Live Preview and Source

Matt asked for spell checking on 2026-12-18: misspelled words underlined in red, with suggestions in Markpad's own
right-click menu, which he chose over WebView2's own menu. Section 5 of the PRD had left spell check out of phase 1;
it is now PRD EDIT-15.

- **What WebView2 offers, and why it is not used.** A trial in the debug build turned on the browser's checking by
  setting `spellcheck` on CodeMirror's editing element. WebView2 underlines with Windows' spell checker, but only
  the words typed after the page loads: a document opened with mistakes shows none until each line is edited. Its
  right-click data (`ContextMenuRequested`) gave the suggestions as items with blank labels and no Add to
  dictionary, so Markpad's menu could not show them. The browser's checking stays off, as CodeMirror sets it.
- **`Markpad.Adapter.Spelling`**, a new adapter, checks words with the same checker, through COM:
  `ISpellCheckerFactory`, then `ISpellChecker.Check` to tell whether a word has an error, `Suggest` for the words to
  write instead, and `Add`, which puts a word in the user's dictionary for the language, shared with every program
  that uses Windows' checker. `Suggest` alone does not tell a correct word from a misspelled one: it answered
  `garden` as it answered `recieve`. Only `WindowsSpelling`, its COM interfaces and `AddSpellingAdapter` are
  Windows-only; the contracts (`ISpelling`, `SpelledWord`, `SpellingAdvice`, `LanguageTag`) are plain data, so the
  Application's bridge types compile for Linux too. The language is Windows' display language
  (`CultureInfo.CurrentUICulture`), which WebView2 also uses. When Windows has no checker for it, every word is
  correct and nothing is underlined.
- **Underlines are Markpad's own.** A view plugin in `spelling.ts` collects the words in view that it has not asked
  about, 300 ms after typing or scrolling stops, and sends them in one `checkWords` message; the host answers with
  the misspelled ones (`misspelledWords`), which the page keeps for every tab and underlines with a red wavy line
  (`.cm-misspelled`). The word being typed at the cursor is not underlined until the cursor leaves it.
- **Which words.** `spellingWords.ts` splits words as a browser does: letters, with apostrophes inside them; a word
  beside a digit or an underscore is left out. Nothing that is not prose is checked: code and code blocks, URLs and
  autolinks, HTML, link labels, front matter at the top between `---` or `+++` lines, wikilinks and embeds, math,
  tags, block identifiers and bare web addresses.
- **The menu.** A right-click on a word that spelling covers asks the host (`checkWord`) whether it is misspelled
  and what to write instead; the answer comes at once, and the menu opens after it, or after a second without one.
  For a misspelled word, up to five suggestions and Add to dictionary head the menu. Choosing a suggestion replaces
  the word, if it is still there, and leaves the cursor after it.
- **The setting.** `checkSpelling` in `settings.json`, on by default, with "Check spelling, in Live Preview and
  Source" in the settings window. The preferences message carries it as `spellCheck`, false on Linux, where the
  settings window hides the box. Plain text, YAML and TOML are never checked: a plain-text tab is as often a log or a
  data file as prose.
- **Left out:** Linux (WebKitGTK has no checker Markpad reaches), choosing a language other than Windows' display
  language, Ignore once, and checking Read mode, which is a view.
- **Tested:** unit tests for the contracts' values, the three spelling messages each way, and `SpellingAdviser`;
  integration tests against Windows' own checker (`recieve` misspelled with `receive` suggested, `garden` correct,
  and no checker for an unknown language); Vitest for the words covered and left out, the ranges not checked,
  the request numbering and its time limit, and the setting in each mode. Add is not run by the tests, since it
  changes the dictionary of the account that runs them.
- **Tried in the app** with the debug build isolated, on an invented note: `sentense` and `mispeled` were underlined
  as the note opened, while the misspelled words in inline code, a code block, a URL, a wikilink, a tag and front
  matter were not; a right-click with the real mouse on `sentense` put `sentence` and Add to dictionary at the top
  of the menu, and choosing it replaced the word; on `mispeled` it offered `misspelled` and `misplead`, and after
  choosing, typing went after the word; words typed then were underlined once the cursor left them. Add to dictionary
  was not tried, as it would change Matt's own dictionary.

### 12.32 The website, and the README for users

Matt asked on 2026-12-18 for a page he can share on social media and link to from elsewhere, with a Download
section, in the manner of Notepad++'s site, and for the README to speak to people who use Markpad rather than to
those who build it. Velopack stays: its updates are the reason to install. The Microsoft Store and winget were
considered and left out, since the people Markpad is for find software through a search engine.

- **`site/`** holds the website, published to <https://mattonweb.github.io/Markpad/> by `.github/workflows/pages.yml`
  on each push to `main` that changes it. It is two pages of plain HTML and one style sheet, with no build step and
  no tracking: a home page with screenshots and what Markpad does, and `download/`, which links the installer, the
  portable zip and the AppImage, and says what Windows shows while the installer is unsigned. The download page asks
  GitHub's API for the newest release's version and date; without an answer it still works. Both pages follow the
  reader's light or dark setting.
- **Links that never go stale.** Every download link is `releases/latest/download/<file>`, which GitHub sends to the
  newest release, so neither the site nor the README changes when a version is released. They depend on Velopack's
  file names, `MarkpadApp-win-Setup.exe`, `MarkpadApp-win-Portable.zip` and `MarkpadApp.AppImage`.
- **For search and sharing:** each page has a title and description, a canonical address, Open Graph tags with a
  1200 by 630 preview, and the home page describes Markpad as a `SoftwareApplication` for search engines;
  `robots.txt` and `sitemap.xml` list the pages.
- **Screenshots** are of an invented note, taken from the debug build isolated as usual, with the window's own
  frame, in light colors.
- **`README.md`** now opens with what Markpad does, a screenshot and the download link, then Install, updates,
  unsaved text, settings and reporting a problem. **`CONTRIBUTING.md`** has the repository's map, what Markpad is
  built with, building and testing, releases and the website.
- **Left out for now:** a page per release, as Notepad++ has, and a change log. Signing, which would end the
  warnings, is waiting on an application to SignPath, which `docs/BACKLOG.md` holds.
- **Setting up:** GitHub Pages has to be set to deploy from GitHub Actions in the repository's Settings › Pages
  before the workflow can publish.

### 12.33 A lighter icon

Matt asked on 2026-12-18 for the icon's # to be less bold and a little smaller, so the blue band could be shorter;
he chose this version from a comparison with the old one at every size.

- **The large drawing** (`markpad.svg`, 32 pixels and up): the #'s strokes are 8 units instead of 16, one pixel at
  32 pixels, and the # is 64 units square instead of 80. The band is 96 units tall instead of 112, keeping its
  center and a 16-unit margin above and below the #.
- **The small drawings:** the 24-pixel band is 8 pixels tall instead of 10, around the same 6-pixel #, whose
  strokes were already one pixel. The 16-pixel drawing is unchanged: its # is the smallest that still reads as one.
- **`BuildIcon.cs`** read each screenshot as soon as Edge's launcher exited, but Edge now writes it a moment later,
  so the tool failed with no picture. It now waits for each file to appear and stop growing, and deletes Edge's
  temporary profile once Edge lets go of it.
- The website's `site/images/markpad.svg` and `markpad.png` are copies of the new icon.

### 12.34 Choosing the encoding and line endings

Matt asked on 2026-12-18 for PRD EDIT-10, the last of the PRD's Could requirements in the editor, as a command on
the tab rather than a setting: the encoding and line endings belong to each file.

- **The status bar's encoding and line endings are buttons** (`FormatMenus` in the Application, as the tab list's
  menu is made in code). The encoding menu offers UTF-8, UTF-8 with BOM, UTF-16 LE and BE (with a byte-order mark),
  the system's code page, which Markpad reads a file in when it is not valid UTF-8 (Windows-1252 on English
  Windows), and the tab's own encoding when it is none of these. The line-endings menu offers CRLF and LF for every
  line. Each marks the tab's own choice with a check; lines that end in more than one way mark neither.
- **A choice changes what the next save writes, never the text.** `IWorkspace.ChangeFormat` takes a `FormatChoice`
  and gives the session the new encoding, byte-order mark and, when chosen, one ending for every line break. The
  text and its version stay, so an edit the page made against that version still applies, and a line typed after
  LF is chosen takes LF, as new lines take the most common ending. A text with no line breaks has no endings to
  change, so the line-endings button is disabled for it.
- **The tab is modified until it is saved.** `DocumentSession` keeps the encoding and byte-order mark the file was
  last loaded or saved in, beside the text it already kept, and a tab whose encoding differs from it is modified, so
  it shows its dot, asks before it closes, and its choice is kept by the session store until it is saved. Choosing
  the file's own encoding again leaves nothing to save.
- **A save that cannot hold the text is refused, as before.** The save already refused text its encoding cannot
  represent and wrote nothing; its notice now says to choose UTF-8 in the status bar to keep the characters.
- **Not built:** reopening a file in another encoding when Markpad read it in the wrong one (built later, section
  12.42); CR, classic Mac OS's ending, as a choice, though a file that has it keeps it and the status bar still names
  it; and a setting for the format of new files, which stay UTF-8 with CRLF (built later, section 12.46).
- **Tried in the app:** on an invented note in UTF-8 with CRLF and an é, choosing UTF-8 with BOM put the dot on the
  tab and the name in the status bar; choosing LF then Save wrote the mark, LF on every line and é as two bytes, and
  took the dot away. Choosing Western European (Windows) then Save wrote é as the one byte 0xE9, with no mark. The
  refused save was tried only in the unit tests, since typing a character Windows-1252 lacks needs the keyboard.

### 12.35 The settings window in tabs

Matt found on 2026-12-18 that the settings window had grown too tall: it sized itself to its content and could not
be resized, so on a short screen its last settings and its buttons fell below the screen's edge. He asked for a
scroll bar or tabs.

- **Three tabs down the left**, as Obsidian's and Windows' settings are: General (theme, how Markdown opens, what a
  new tab holds, keeping tabs, updates), Editor (the font, line numbers, wrapping, spelling) and Files (images, and
  the PDF's paper and margins). Each holds about five settings, so none scrolls on an ordinary screen.
- **One fixed size**, 640 by 440 (464 since section 12.46), which fits a 768-pixel-high screen, so the
  window does not change height as the tabs change. Each tab is in a scroll viewer, for a screen shorter still.
- **The buttons and a setting's problem stay below the tabs**, so Save, Cancel and Edit settings.json are always in
  view, and a value Markpad cannot use is explained whichever tab it is on. PDF paper and margins, which shared a row
  to save height, have a row each again.
- No setting, binding or view model changed.
- **Tried in the app:** in the debug build, each tab showed all its settings with room to spare, and a pasted-images
  folder of `a<b` showed its problem above the buttons and disabled Save.

### 12.36 Pictures with several sizes

Matt asked on 2026-12-18 whether Markpad shows a `<picture>` element with `srcset`: a flat-file CMS he is building
keeps a post's images in a catalog away from its `.md` file, makes several sizes of each at upload, and writes the
post's HTML with `<picture>` and `srcset`. It did not: `picture` and `source` were not on the sanitizer's allow list,
so a `<picture>` was removed with the `<img>` inside it, and `srcset` was stripped from an `<img>`.

- **The sanitizer allows `picture`, `source`, `srcset`, `sizes` and `media`.** `srcset` is a list attribute in
  HtmlSanitizer 11 (`UriListAttributes`): each candidate is checked against the allowed schemes on its own, and one
  that fails is dropped while the rest stay. An image's `markpad:` address is kept in a `srcset` and in a `source`, as
  it is in `src`. A `source` outside a `picture` is harmless, since `video` and `audio` are still not allowed.
- **`ImageAddressRewriter` resolves each `srcset` candidate as it does `src`**, on an `<img>` and on a `<source>`
  inside a `<picture>`, parsing the list with AngleSharp's `SourceSet` so a comma inside an address does not split
  it. A found file gets its token address, with its descriptor (`800w`, `2x`) kept, and every candidate is an
  `ImageResource`, so the catalog lets the page read it (PRD IMG-7) and the export copies or embeds it.
- **A candidate that is missing or blocked is dropped, with no placeholder**, because the image's own `src` still
  shows. A `source` with no candidate left is removed, so the browser falls back to the `<img>`. An `<img>` with a
  `srcset` and no `src` is not a missing image; it keeps having no `src`.
- **Export:** `ImageLinks` stopped an image address at a comma too. An escaped file name never holds one, and without
  this the comma after a candidate with no descriptor was swallowed with the address.
- Markdig treats a `<picture>` on a line of its own as a raw HTML block, so a multi-line `<picture>` shows in Read
  mode and as one block in Live Preview.
- **Tests:** the sanitizer, the rewriter and `ImageLinks` have unit tests, and the exporter copies each size of a
  `<picture>` in the folder form; `raw-html.md` has a `<picture>`, and its golden HTML and Live Preview map show
  it; `script-links.md` has a `javascript:` and a `data:` candidate, and the hostile-content check now looks
  inside `srcset`.
- **Tried in the app:** in the debug build, an invented post whose images were in a catalog folder beside the posts
  folder showed, in Live Preview and Read mode, the 1600-pixel size a wide window chose from a `<picture>`, the
  800-pixel size a `2x` candidate chose, and the 400-pixel `<img>` of a `<picture>` whose one source was missing.
  A narrow window, where the `media` query would choose the `<img>`, and export from the menu were not tried.

### 12.37 A second window, by dragging a tab out (PRD TAB-4)

Matt asked on 2026-12-19 for TAB-4, the last Could item: dragging a tab out of the window opens it in a second
window. Until now everything assumed one window: `App` builds one `MainWindow`, and its view model shows every tab the
workspace holds.

**Matt's decisions (2026-12-19):**

- **The next start shows every tab in one window.** Coming back after a restart as several windows would be odd, so
  the session file does not change: it keeps one tab order, the windows' tabs one after another, and one selected tab.
- **Closing one of several windows closes its tabs**, asking about unsaved changes as closing each tab would, and the
  other windows carry on. Closing the last window quits as today, keeping its tabs when tabs are kept.
- **A tab dragged onto another window's tab strip moves there**, and a window left with no tabs closes. No menu item
  moves a tab.
- **Files from Explorer, Open with or a second start open in the window used last**, which comes to the front. A file
  already open in any window has its tab selected there, and that window comes to the front.

**The plan.** The workspace stays the one owner of every tab's text, and stays unchanged: a window is a view of some
of its tabs. Each window keeps its own page, so its own WebView, and its own view model.

- **Step A: windows as a set, and dragging a tab out.** A `WindowSet` in the Application opens windows and knows
  which was used last. It takes over from `App` what happens once per run (the settings' changes, the instance
  channel, the restart registration, the update checks) and hands each window what is its own (the page, the outline,
  the zoom). Each window reports its tab order to the set, which gives the workspace every window's tabs in a row and
  the last-used window's selection. A workspace notice goes to the window holding its tab. A tab released outside
  every Markpad window opens a new window where it was released: its text is flushed from its page, it leaves its
  window, and the new window shows it; the only tab of a window is not dragged out. Its undo history stays behind.
  Closing a window that is not the last closes its tabs.
- **Step B: dragging a tab into another window.** A tab released over another window's tab strip moves into it at
  that place, and a window left empty closes.

**What was built (both steps, 2026-12-19).**

- `Views/WindowSet.cs` opens the windows and decides what a drop and a close mean; `Views/OpenWindows.cs` keeps them
  in the order they were last used, and the quit under way; `Views/WindowBuilder.cs` builds a window and its view
  model, which `App` did; `App` now opens only the first window and does what happens once per run.
- `Services/WindowWorkspace.cs` is each window's view of the workspace: everything passes through but `Arrange`,
  which the window set answers with every window's tabs, the window used last at the end, and that window's selected
  tab. The workspace itself did not change.
- `TabDragging` reports where each drag ends in screen pixels. Released over another window's tab strip, or the
  strip's height above or below it, the tab moves there; released outside its own window, it opens in a new window
  the size of its own, with its outline and zoom, placed so the tab is under the pointer. The only tab of a window is
  not dragged out.
- `MainWindowViewModel` has `ReleaseAsync`, which flushes the tab's last edits and makes the page forget it, and
  `Adopt`, which shows it in the other window; its disk-change notices moved to `ViewModels/DiskNotices.cs` to keep
  it under the ceiling. `TabStripViewModel.ShowElsewhere` selects a tab another window holds, as when its file is
  opened again from Explorer or a link, rather than showing it twice.
- Closing a window passes the reason to the window set: when Markpad shuts down, or the window is the last, every
  window quits as one; otherwise the window's tabs close as Close all closes them, asking about unsaved changes.
  Restart to update now asks to quit (`IWindowServices.Quit`, which was `Close`) rather than closing its window.

**Not built, or not the same as one window.** Section 12.41 later built three gaps listed here: a moved tab's
undo history, Untitled numbers across windows, and update checks after the first window closes.

- On Linux a second window makes a second GTK thread for its page, which has not been tried.

**Tried in the app:** in the debug build with three invented notes, a tab dragged out over another program opened in
a new window that showed it in Live Preview; dragged back between two tabs of the first window, it went there,
selected, and the emptied window closed. With two windows, closing the first closed its tabs and left the second;
closing the second quit, and the next start showed only its tab. A second start naming a file open in the other window
selected it there and brought that window to the front, adding no tab where it started. Closing a window with an
unsaved tab asked about it: Cancel kept the window and its text; Don't Save closed only that window and left the file
as it was. Not tried: quitting with two windows open, which only Restart to update and Windows shutting down do.

### 12.38 Previews of headings in the same note, and previews inside previews

Section 12.23 left two parts of the link preview unbuilt: a link to a heading in the same note, and a link inside
a preview. Both are built as Obsidian's page preview has them. No project or package was added.

- **A heading in the same note:** a link such as `[first frost](#first-frost)` or `[[#Sowing]]` now gets a
  preview, as a link to another note does: on a plain hover in Read mode, with Ctrl held in Live Preview and
  Source. The page now asks about an anchor (`mayPreview` refuses only a bare `#` and an address with a scheme).
  `LinkPreviewer` answers a `LinkKind.Anchor` link by rendering the shown tab's text as it stands, unsaved changes
  and all, from the tab's location, named as the tab is, and scrolled to the heading or block. An untitled tab has
  a preview too. A footnote reference, whose anchor is the footnote, shows the footnote.
- **A place that is not there:** an anchor-only link whose heading or block the rendered note does not hold shows
  nothing, rather than the note's top. A link to another note's missing heading still shows that note's top, as
  before.
- **Previews inside previews:** a link in a popup gets a popup of its own on a plain hover, in every mode, since a
  popup is a view and nothing in it is being edited. `previewLink` now carries `preview`, the request the popup it
  is in answered, as `linkActivated` does, and the host finds the link among that preview's links, so an anchor
  alone leads into the note the popup shows. The host keeps the links of the 16 newest previews it answered, by
  request, where it kept only the newest; a click in a nested popup is followed the same way.
- **How the popups close:** the page keeps the popups as a stack, each over the one its link is in. The pointer
  keeps open every popup up to the deepest one it is over, or whose link it is over; the ones above close after
  the same 300 ms. A scroll or a click inside a popup closes only the popups above it, which were placed by links
  that have moved. A key, a click outside them all, the window losing focus or another tab showing closes them all.
  A popup's name, clicked, follows its link from the note that holds it.
- **Tested:** unit tests cover a heading of the shown tab, one of a tab no longer shown, a link found in an older
  preview's links, the bridge's new field, and which addresses the page asks about.
- **Tried in the app** in the debug build on invented notes: in Live Preview, Ctrl over
  `[first frost](#first-frost)` showed the note named Planting at its First frost heading, and `[[#Sowing]]` did the same at Sowing; a link to a
  missing heading showed nothing, in the document and in a popup. Ctrl over `[[Beds]]` and then a plain hover over
  its `[[Seed list]]` showed both popups; the pointer back on the Beds popup closed only Seed list's, and its
  `[east bed](#east-bed)` opened a second Beds popup. A click on `[[Seed list]]` in that one opened `Seed list.md`.
  In Read mode a plain hover over the same-note link and over a footnote reference showed their previews.

### 12.39 More PDF papers, a custom paper and custom margins

Section 12.21 left custom margins and other papers unbuilt. Matt chose on 2026-12-19 a margin for each side, A3, B5,
Tabloid, and a paper of any size. No project or package was added.

- **More papers:** `pdfPaper` takes `a3` (297 by 420 mm), `b5` (ISO B5, 176 by 250 mm) and `tabloid` (11 by 17
  inches, GTK's `na_ledger`), and `custom`, which is the size in `pdfPaperSize`.
- **Custom margins:** `pdfMargins` takes `custom`, which is the margins in `pdfMarginSides`.
- **Two new settings**, objects of millimetres, used only when their choice is `custom`:
  - `pdfPaperSize`: `{ "width": 210, "height": 297 }` by default, each side from 50 to 1200 mm;
  - `pdfMarginSides`: `{ "top": 10, "right": 10, "bottom": 10, "left": 10 }` by default, each from 0 to 50 mm,
    which leaves the smallest paper 20 mm to print on, so no check across settings is needed.
  An object that misses a number, holds another key, or is out of range falls back to its default and is reported,
  as any other setting is (`SettingsParser.Measures`). Decimals are allowed. Both are data types in the settings'
  contracts, `PdfPaperSize` and `PdfMarginSides`.
- **`PdfPageSetup`** now takes the settings and carries a margin for each side. A custom paper has no PWG name:
  WebView2 takes its size as any other, and GTK makes it with `gtk_paper_size_new_custom`.
- **The settings window** lists the new papers, and Custom size and Custom margins show number boxes under their
  list: width by height, and Top, Bottom, Left and Right in two rows. The Files tab still fits without scrolling. A
  box left empty stops Save and says why; a number out of range is pulled into range by the box itself when it loses
  focus.
- **Printing is unchanged:** the print dialog has its own paper and margins.
- **Tested:** unit tests cover each paper's name and size, the custom paper and margins, both objects read and
  saved, bad objects reported, and the window's boxes built and refused.
- **Tried in the app** in the debug build, with `settings.json` holding a custom paper of 120 by 180 mm and
  margins of 20, 8, 15 and 30 mm: no setting was reported; the Files tab showed both, with each box filled; Export
  as PDF wrote a 120 by 179.9 mm page whose text began 29.9 mm from the left and whose footer ended about 8 mm
  from the right. The Linux PDF was not tried.

### 12.40 Page errors read back to the source

Section 12.20 left a page error's frames pointing into the built, minified scripts, which cannot be read without
the build's source maps. Now each build writes them and each release publishes them. No project or package was
added.

- **Hidden source maps:** both Vite builds set `sourcemap: 'hidden'`, which writes each script's map beside it but
  leaves the script without the comment that names it, so the page never asks for one.
- **Left out of the app:** `WebBuild.targets` embeds every built file but the `.map` files, so the app is the size
  it was; a local build's maps stay in the gitignored `Assets/Web` folders.
- **Published with each release:** the Windows job of `release.yml` zips the maps from its own build, keeping their
  folders, as `markpad-<version>-sourcemaps.zip`, about 5 MB, and the publish job adds it to the release last, so a
  failure there leaves the release whole. The Linux build makes the same scripts from the same lockfile.
- **`src/web/scripts/stack.mjs`** reads a log back: given a folder of maps and a log file, it prints the log with
  each frame it can place, with or without the script's address, written as the source's file, line and column. It
  finds a script's map by name under the folder, and reads maps with Node's own `SourceMap`, so it needs no
  package. `CONTRIBUTING.md` says how to use it.
- **Tested:** Vitest tests cover frames rewritten and left alone, and finding a map in a folder below.
- **Tried:** the release's zip steps, run here, made a 5 MB zip of the 65 maps. In the debug build, a change past
  the end of the document dispatched from a timer logged a RangeError with six frames in `document-BzbiCBqS.js`; the
  script, given the unzipped maps and the log, wrote each as a place in `@codemirror/state` or `@codemirror/view`,
  the first at the line that throws the RangeError. The release workflow itself has not run with the change.

### 12.41 A second window, the gaps closed

Section 12.37 left three ways in which two windows were not yet one Markpad. Matt asked for all three on
2026-12-19. No project or package was added.

- **A moved tab keeps its undo history.** Before the tab leaves, its window asks the page for its last edits with
  `history` set, and the page answers `flushed` with CodeMirror's history as JSON (`historyField`, in
  `src/web/document/src/moves.ts`) and the length of its text. The host keeps the JSON as `EditHistory`, never
  reading inside it, and hands it to the other window as part of `MovedTab`; that window's `TabPresenter` gives it
  to its page with the tab's text. `HistoryMessageWriter` writes it into the load message only when the text is at
  the version the history was written at, and the page uses it only when the text's length matches too, since a
  history for other text would undo the wrong edits. A history the page cannot read costs only the undo steps.
- **Untitled numbers are free across windows.** `TabStripViewModel.UntitledEverywhere`, which the window set gives
  each strip, lists every window's untitled numbers, so a new untitled tab takes one no window shows. A moved tab
  keeps its number (`TabStripViewModel.Add` with a number).
- **Updates follow the window used last.** The start's check and the daily one run in the window used last
  (`WindowSet.CheckForUpdatesAsync`). When a window closes while its notice still offers Restart to update, the
  window used last offers it (`UpdatesViewModel.OfferReadyAsync`, which the adapter answers at once, since the
  update is ready). Restart to update chosen in any window, open or closed since, restarts Markpad after the update
  installs (`WindowSet.RestartsAfterQuit`); before, only the first window's choice counted, so Restart to update in
  a second window installed the update without starting Markpad again.
- **Tested:** Vitest tests cover a history carried, a cursor kept, no history, and a history for text of another
  length; MSTest tests cover the flush and load messages, reading the answer, the presenter handing a history once,
  Untitled numbers across strips and a kept number, and a ready update offered with the setting off.
- **Tried:** in the debug build with two invented notes, two separate edits to Beds, then its tab dragged out over
  another program: the new window showed Beds unsaved, and Ctrl+Z twice there undid both edits, after which the tab
  showed no unsaved dot. With Untitled open in the new window, New tab in the first window opened Untitled 2. Not
  tried: an update notice moving to another window, which needs a published update newer than the build.

### 12.42 Reopening a file in another encoding

Section 12.34 left this unbuilt, and Matt asked for it on 2026-12-20 (PRD EDIT-16). A file with no byte-order mark
that is not valid UTF-8 is read in the system's code page (PRD OPEN-8), so a Cyrillic or Japanese file opens garbled
on English Windows, and choosing an encoding in the status bar only changed what the next save wrote. No project or
package was added.

- **The encoding menu ends with Reopen with encoding**, whose own menu lists UTF-8, UTF-16 in both byte orders, and
  17 older code pages by name: Windows' own, the East Asian ones, KOI8-R and two of DOS, with the system's and the
  file's own among them. The file's is checked. An untitled tab has no file, so the item is disabled.
- **The file is read again, and never written.** `IDocumentStore.ReadAsync` and `TextDecoder` take an optional
  encoding, which replaces detection; that encoding's byte-order mark is skipped when the file has it. Bytes not valid
  in it open read-only (PRD OPEN-9), whose notice now points to this menu. A file that is not text in it, as UTF-16 is
  not in a code page, leaves the tab as it was, and a notice says so.
- **Edits are asked about first**, with the question closing a tab asks: Save writes them in the encoding the tab
  had, then the file is read again. `TabSnapshot.TextModified` tells edits from an encoding only chosen for the next
  save, which reopening drops without asking: saving garbled text in another encoding would write it garbled.
  `EncodingReopener` in the Application does this when the status bar asks.
- **The tab keeps to the encoding.** `DocumentSession.ReadAs` holds it, and Reload, a change on disk and a restart
  read the file in it; `session.json` has it as `readAs`, which an older Markpad ignores. The watcher still detects an
  encoding, so the workspace reads a changed file again. After a save, `ReadAs` is the encoding saved in. Closing the
  tab forgets it.
- **Screen readers now hear the menus' items.** The items of both status bar menus are drawn as a line with a check,
  which gave them no accessible name; each now has one.
- **The 500-line ceiling:** the workspace's status mapping moved to `OutcomeMapper`, and `Reloaded` to
  `SessionChanges`. `MainWindowViewModel.cs` is at exactly 500 lines.
- **Not built:** guessing a code page from the text; reopening a file refused as not text, which has no tab; and
  previews and embeds of a note no tab holds, which still detect its encoding.
- **Tested:** unit tests for reading in a chosen encoding (Windows-1251, Shift-JIS, a skipped mark, bytes not valid in
  it), the workspace (reopening, saving after it, a change on disk, a restart, a refusal, an untitled tab) and the
  menu's list. A throwaway check of 200,000 random byte strings in each of the 17 code pages found none that decoded
  without error and encoded back to other bytes, so a strict decode is enough to say a file is safe to edit.
- **Tried in the app** with the debug build isolated, on an invented note in Windows-1251, which opened garbled as
  Western European: Cyrillic (Windows) made it readable with no unsaved dot. With a letter typed, UTF-8 asked to save;
  Cancel kept the edit, and Save wrote Windows-1251 bytes and then showed the file read-only with the notice. Back in
  Cyrillic, a change written by another program and a restart both showed readable text. An invented UTF-16 note
  refused Cyrillic and kept its text.

### 12.43 A list of YAML and TOML problems

Section 12.27 left this unbuilt, and Matt chose it on 2026-12-22 (PRD PLAIN-8). The status bar said how many problems
a file has, but finding them meant scrolling for the marks. No project or package was added: the list, F8 and Shift+F8
are `@codemirror/lint`'s own.

- **The count is a button.** `StatusBarViewModel` raises `ProblemListRequested`, and `SyntaxPresenter`, which now takes
  the status bar rather than a callback, sends the page a `problemList` message (`EditMessageWriter`). The same click
  closes the list. The button hides with no problems; an open list then says "No problems" until it is closed.
- **The list** is CodeMirror's lint panel under the editor, in the app's font and colors, with each problem's line
  first, as the status bar writes it. The line travels as the diagnostic's `source`, which the hover box hides. Arrows
  or a click go to a problem, Enter returns to the text, and Escape, the close button or Ctrl+Shift+M closes it. Each
  tab keeps its own list open or closed, and switching to plain text closes it.
- **The keys** are in `problemTools` (`problems.ts`), part of the YAML and TOML languages only. The panel ignores the
  editor's keys, so F8, Shift+F8 and Ctrl+Shift+M have a scope of their own that a listener runs while the list has the
  keyboard. As with Ctrl+G, they need the keyboard in the page.
- **Dark mode:** the hover box had light text on CodeMirror's light background, which F8 would have shown each time,
  and the chosen problem's highlight had the same fault. Both now have dark colors; the rest came in section 12.44.
- **The 500-line ceiling:** `editorModeOf` moved to `syntax.ts`, and `DocumentView` sends what waits for the page in
  one loop. `MainWindowViewModel.cs` is still at exactly 500 lines.
- **Not built:** the list's mark following F8. It shows only while the list has the keyboard, so it never points at a
  problem the cursor left.
- **Tested:** unit tests for the button's request, none without problems, and the message; Vitest for the line.
- **Tried in the app** with the debug build isolated, on an invented TOML file with eight problems and a YAML file with
  one: F8 and Shift+F8 from the text, F8 from the list, the button, a click and the arrows in the list, Enter, Escape
  and the close button, a problem fixed with the list open, and plain text, where the keys do nothing.

### 12.44 The editor in dark mode

Trying the list of problems (section 12.43) in dark mode on 2026-12-22 showed that the editor was still light in most of
its parts, and Matt asked for the fix (PRD UI-1, QUAL-3). CodeMirror draws its light theme unless a tab's state says it
is dark, and none did: YAML keys were dark blue on black, the gutter and the find panel stayed light, and Live
Preview's cursor was black on a dark page. No project or package was added.

- **The theme is part of each tab's state.** `theme.ts` holds the dark theme, which also tells CodeMirror's own parts
  to use their dark colors. It sits in a compartment beside the editor's settings (`dark` in `EditorPreferences`), so
  a change of scheme reaches every open tab. The page sees the scheme itself, through `prefers-color-scheme`, which
  follows Windows or Markpad's own setting; no message was added.
- **Syntax colors** are CodeMirror's light style with each color replaced by a lighter one of the same hue, so a new
  release's tags carry over. A light color added later has no dark one, and a test fails until it is given one.
- **The gutter, cursor line, selection, matches and panels** have colors of their own, since CodeMirror's dark ones are
  faint for the selection and cyan and magenta for found text.
- **Light mode** looks as it did.
- **Not built:** a font and layout of Markpad's own for the find panel, which is CodeMirror's in both schemes.
- **Tested:** Vitest for each dark syntax color's contrast, at least 4.5 to 1 on the cursor's line, for the style each
  scheme picks, and for a kept tab turning dark.
- **Tried in the app** with the debug build isolated and its theme set to dark, on invented YAML, TOML and Markdown
  files: Source, Live Preview, the list of problems, find and its matches, a selection, and a change to light and back
  with several tabs open.

### 12.45 The errors the page catches, in the log

Section 12.20 left out the errors the page's own code catches and recovers from, such as a diagram Mermaid cannot draw:
they went only to the browser's console, which nobody sees. Now they reach the log too (PRD QUAL-4). No project or
package was added.

- **`caught` in `errors.ts`** takes each such error with what the page was doing, one of a fixed list of phrases
  (`CaughtWhile`), so the phrase cannot carry document text. It covers drawing, copying and saving a diagram; copying
  code, a document, a selection or an image; pasting and opening an image; and a moved tab's undo history that cannot
  be read.
- **CodeMirror's own catches:** CodeMirror catches what its plugins and listeners throw and writes it to the console,
  so those errors never reached the log either. The editor's `exceptionSink` now hands them to `caught`.
- **Diagrams** are drawn by the render package, which exported HTML shares and which has no log. The page gives it a
  listener (`onDiagramFailure`); an export sets none.
- **No document text:** a stack starts with the error's message, and Mermaid's quotes lines of the diagram, one of which
  could begin with "at" and pass for a frame. The message is now cut off the stack before its frames are read, and only
  the run of frames at the stack's end counts. This holds for uncaught errors as well.
- **Limits:** a page load reports the same caught error once, since a broken diagram fails again at each pause in typing
  and each redraw, and at most 20 different ones. Uncaught errors keep their own 20.
- **In the log** a caught error is a warning, such as "While drawing a diagram, the document page caught
  UnknownDiagramError, at detectType (…)"; an uncaught one is still an error. `PageErrorReported.Doing` carries the
  phrase.
- **Not logged:** math KaTeX cannot read, which KaTeX shows in red without telling the page, and an image that is
  missing, which is the document's state rather than a failure.
- **Tested:** Vitest for messages with lines that look like frames, the same error reported once, the two limits, and a
  history that cannot be read; unit tests for reading the phrase and for the warning.
- **Tried in the app** with the debug build isolated, on an invented note with three broken diagrams: each was logged
  with its kind and place, and none of the note's text was. The first time Mermaid loads, a diagram's stack is
  shorter, so two of them were logged a second time when Read mode drew them again; changing the theme twice after that
  logged nothing more. An error thrown in an editor listener, an image that could not be opened and an uncaught error
  were logged as they should be. The copying, saving and pasting failures were not tried.

### 12.46 The format of new files

Section 12.34 left new files always UTF-8 with CRLF. Two settings now choose what they are saved as (PRD EDIT-17). No
project or package was added.

- **`newFileEncoding`** is `utf8` (the default), `utf8bom`, `utf16le` or `utf16be`, and **`newFileLineEnding`** is
  `crlf` (the default, on Linux too) or `lf`. In the settings window they share a row, Save new files as, in the
  General tab. The window is 24 pixels taller, so the tab still does not scroll. The system's code page is not
  offered: a save it cannot hold is refused, which a new file should not run into.
- **`NewFileFormats`** in the Application turns the settings into a `FormatChoice`, which `IWorkspace.CreateUntitled`
  takes. The status bar shows the format from the start. A change of the settings reaches tabs opened after it.
- **`LineEndings.Next`** is the ending a new line takes: the most common one, or, in a text with no line breaks, the
  one chosen for its first. Before, such a text always took CRLF, so an empty tab had nowhere to keep LF. An edit
  passes `Next` on, so a file with LF endings whose text is all deleted and typed anew now keeps LF. Two texts with no
  line breaks are equal whatever their `Next`, since it is not in the file.
- **The session store** keeps `nextEnding` with a tab's text, and now writes an untitled tab even when it is empty, so
  its format comes back after a restart, one chosen in the status bar too. A file written by an earlier version has
  no `nextEnding` and reads as CRLF.
- **Not built:** the settings did not reach an opened file that is empty or has one line, and the status bar's line
  endings could not be changed until a text had a line break. Both were built the next day, below.
- **Tested:** unit tests for the settings' words, the window's choices, the format each gives, a save as UTF-16 with
  LF, a restart with an empty tab and with one line, and an LF file cleared and typed again.
- **Tried in the app** with the debug build isolated and the settings at `utf16le` and `lf`: a new tab showed UTF-16 LE
  and LF with no dot; after a restart with the settings back at their defaults the empty tab still did, and a line
  typed in it was kept as LF. Saving to a file was tried only in the unit tests.

**Texts with no line breaks, 2026-12-24.** Matt asked for the two gaps above to be closed.

- **An opened file with no line breaks** takes the `newFileLineEnding` setting for its first. `IWorkspace.OpenAsync`
  takes the ending as `firstEnding`; a file that has line breaks ignores it, and the encoding stays the file's own.
- **The line-endings menu always works.** In a text with no line breaks it marks the ending the first one takes, and a
  choice changes that. It alone is no change to save, as nothing in the file differs, so the tab gets no dot.
- **A tab keeps its next ending** when its file is read again, whether by a reload, Reopen with encoding or a change on
  disk, and across a restart: `session.json` has `nextEnding` for every tab (`DocumentSession.FirstEnding` until the
  text loads). A tab kept by an earlier version has none, so a file in it with no line breaks stays CRLF until it is
  changed in the status bar or closed and opened again.
- **`LineEndings` are now equal only when `Next` is too**, or the window would take a changed `Next` for the same
  snapshot and not show it. `WritesAs` compares what is written, which is what says whether a text is modified.
- **Tested:** unit tests for an empty and a one-line file opened, reloaded and restarted, a file that keeps its own
  ending, a choice in the menu saved with the first new line, and the bar showing it.
- **Tried in the app** with the debug build isolated and the setting at `lf`: an invented one-line file in UTF-8 showed
  LF, with LF marked in the menu; choosing CRLF, starting again, typing a second line and saving wrote `\r\n`.

### 12.47 Editing a table's cells in place

Until now a table showed its source as soon as the cursor was in it. Matt found that this made changing one cell hard,
and asked for a `</>` button to show the source instead (PRD LIVE-13, 2026-12-26). The button alone would have left
every edit in the source, so the cells are edited in place too. No project or package was added, and the host did not
change.

- **The selection decides.** While the editor's selection is inside a drawn table and the editor has the focus,
  `cellEditor.ts` keeps a box, a `textarea`, open in the cell the selection is in. A click, an arrow key, undo and the
  table commands only move the selection. So the cursor is never in a table without being seen, and the commands, the
  toolbar and the status bar work on a cell as they do on any text.
- **Each keystroke is written to the note at once**, as `input.type.cell`, rather than when the box closes, so saving,
  undo and the kept session need nothing new. Escape writes back the text the cell had when its box opened.
- **A cell's place is read from the text each time** (`tableCells.ts`), from its row and column, so nothing the host
  sent can be out of date. A pipe typed in a cell is escaped, and so are the backticks of a code span left open, which
  would take in the cells after it. The box keeps what was typed.
- **Alignment.** Tab in the source has always realigned the table. An edit in a cell keeps a table lined up only if its
  pipes lined up before; in any other table just the cell changes (LIVE-5). Tab after the last cell, and Row and
  Column, still realign it.
- **The box survives the redraw** each new map brings: `TableWidget.updateDOM` changes only the cells whose HTML
  differs and leaves the one with the box. A row or column just added is shown as plain text until its map comes
  (`followText`), so typing straight after Tab is not lost.
- **Which tables show their source** is decided in `previewState.ts`: one asked for with the button, the right-click
  menu's Show table source or Ctrl+/; one Find found text in; and one being typed as Markdown, which would otherwise
  turn into cells partway through a row. It ends when the selection leaves the table.
- **Blocks stay out of cells.** The commands that make a heading, list, quote, code block or table do nothing in a
  cell, the right-click menu leaves them out, and an image or pasted blocks go below the table.
- **Moved:** `preview.ts` was near the 500-line ceiling, so its widgets are in `previewWidgets.ts` and its state in
  `previewState.ts`. `tablePress.ts` has the mouse and the arrow keys' way in, and `cellBox.ts` the box.
- **Also fixed:** the table commands kept no indent, which took a table out of its list item, and Live Preview broke
  words in a table's short columns, which Read mode does not.
- **Not built:** misspelled words are not underlined in a table's cells, as they were in its source, and suggestions
  for headings and emoji do not open there. A table that starts on a list marker's own line, or is in a quote, shows
  its source on a click, as before. Code blocks still show their source on a click.
- **Tested:** unit tests for writing a cell (lined up or not, no outer pipes, empty and missing cells, pipes and
  backticks, an indent), and for when a table is drawn or shows its source.
- **Tried in the app** with the debug build isolated, on an invented note, with real mouse and key events: typing
  across Tab, a new row, Enter, Escape, the arrow keys in and out, Ctrl+B, undo, Find, the menu, both ways to the
  source, a long cell, dark mode, Ctrl+S from a cell, and a restart with the cursor in one. Section 12.51 records
  what was tried later.

### 12.48 Ticking tasks in Read mode

Marking a task done took a switch from Read mode to editing and back, so Matt asked for a click on its checkbox to do
it (PRD NAV-9, 2026-12-26). The rest of Read mode stays a view. No project or package was added.

- **Where a task is written.** For Read mode alone, `RenderOptions.EnablesTasks` has `TaskBoxes` leave the box of each
  of the document's own tasks enabled, with a `data-task-from` attribute, the offset of its `[`. Export, print, copy
  and link previews do not set it, so their HTML is as it was.
- **Only the document's own tasks.** The sanitizer keeps `data-` attributes, so raw HTML could claim to be a task.
  The offset is therefore written behind a secret made for each render (`TaskMark`), and taken out after the
  sanitizer has run; a checkbox without the secret stays disabled and loses the attribute. An embedded note is parsed
  on its own and never marked.
- **The edit.** The page already holds the editor state of a tab shown only in Read mode. `readTasks.ts` hears the
  box's `change` event, from the mouse or Space, and `EditorTabs.setTask` edits that kept state and sends the change at
  once. The host treats it as any edit, so the modified dot, saving and the kept session needed nothing new.
- **No new render.** A tick replaces one character with one, so every other box's offset stays right, and quick clicks
  land where they should. After a tab is selected, a click changes nothing until its new render is in the view, since
  the text may have changed in the meantime. The page also checks that the text there is `[ ]` or `[x]`.
- **Undo.** Ctrl+Z does nothing in Read mode, as before; a second click takes a tick back. Each tick is a step of its
  own in the tab's undo history, for when the tab is edited again.
- **Moved:** `editor.ts` and `document.ts` were near the 500-line ceiling, so what the editor keeps of each tab is in
  `editorTab.ts` and the morphdom patch in `patch.ts`. `tasks.ts` has the edit that Live Preview and Read mode share.
- **Tested:** unit tests for which boxes are enabled and with which offsets, in nested lists, quotes and callouts, and
  for raw HTML, front matter and an embedded note; page tests for the edit, two quick ticks, and undo.
- **Tried in the app** with the debug build isolated, on an invented note, with real mouse and key events: two clicks
  with no wait between them, Space, clicks on the disabled boxes, Ctrl+S, the modified dot, undo and redo in Live
  Preview, a tick after text was added above it, and a restart with unsaved ticks. The scroll position held.

### 12.49 Editing code blocks where they are

A click on a code block showed its source, with the cursor at its start and the box and colors gone. A code block's text
already is its source, so it is now edited where it is, with no `</>` button (PRD LIVE-14, 2026-12-26). No project or
package was added, and the host did not change.

- **Text, not a widget.** The host still sends a block widget. The page reads its HTML (`codeBlockOf` in
  `codeBlocks.ts`), and for code draws a box around the editor's own lines instead, so clicks, the selection, undo and
  Find work on code as on any text. The blocks are followed through each edit, so a new line is in its box at once.
- **Fences.** While the selection is elsewhere, each fence line is drawn as the box's edge; while it is in the block,
  both show. A fence line is as tall as the edge, so nothing moves when it shows. The spaces that only place a block,
  in a list or as an indented block, are hidden and shown with them, which does move its text sideways.
- **Colors** are highlight.js's, as in Read mode: the render package's `codeColorer` lists them for some code, and
  `codeColors.ts` marks the text. Only a block that changed is colored again; one over 50,000 characters is not colored.
- **The fill is a tint** that gives the box's color over the page, since the editor draws the selection behind the text.
- **Copy** (`codeCopy.ts`) copies the code without its fences and the spaces that place it.
- **Arrow keys.** CodeMirror steps by half the height of the first short line it finds. In a note that starts with a
  large heading, that skipped code lines, so `codeKeys.ts` takes a shorter step in a block.
- **A fence not closed yet** at the end of the text keeps the empty line after it, where the next line is typed.
- **Differs from Read mode:** long lines wrap rather than scroll sideways.
- **Not built:** a code block in a quote, or on a list marker's own line, still shows its source on a click, as do
  Mermaid diagrams and math.
- **Tested:** unit tests for reading a block, what is drawn with the cursor in and out, lines added and removed, the
  copied text, and the colors, in lists and indented blocks too.
- **Tried in the app** with the debug build isolated, on invented notes, with real mouse and key events: clicks,
  double-click, typing, Enter, undo, the arrow keys with and without Shift, Copy's button, a fence typed to its close,
  a list, an indented block, a quote, select all, and dark mode. Section 12.51 records what was tried later.
- **Found:** text with a line break that reaches the editor in one piece other than by pasting can lose the line break
  after a drawn block. Section 12.50 records the cause and the fix.

### 12.50 Typing across lines beside drawn blocks (2026-12-26)

In Live Preview, a letter typed over a selection of two or more lines could join lines elsewhere in the note: every
drawn block lost the line break after it, so a code block's fence ran into its first line. Tables, diagrams and code
blocks were all affected, in every version with Live Preview.

- **The cause is in CodeMirror.** It lets the browser change the page, then reads the change back. Its `DOMReader`
  leaves out the line break after a block widget. A change within one line reads only that line, but one across lines
  can read the whole note. `@codemirror/view` 6.44.3 and 6.44.5 both do it, and
  6.44.2 has the same code, so the pin stays at 6.44.3.
- **The fix** (`lineInput.ts`) stops such an input at the browser's `beforeinput` event and makes the edit in the text.
  It takes text typed over more than one line, text with a line break in it, a line end that no key made, and a
  deletion of more than one line that no key made. The editor's input handlers still run first, so `*` typed over
  two lines wraps them.
- **Left to CodeMirror:** typing within a line, pasting, dropping, and an input method's composition.
- **Tested:** unit tests for which inputs are taken and for the edit each makes. The page tests have no browser, so
  they do not cover CodeMirror's reading.
- **Tried in the app** with the debug build isolated, on an invented note, with real key and text events: a letter, an
  emoji, a simulated composition and two lines of text, each at line ends and over selections that cross each kind of
  block; the browser's own delete and new line commands; undo; and wrapping two lines in `*`. A real input method, the
  emoji panel and voice typing were not tried.
- **Not covered:** a deletion that no key made with nothing selected, at the start of a line.

### 12.51 The toolbar in a table's cell, and what was left to try (2026-12-26)

The parts of sections 12.47 to 12.49 that had not been tried in the app were, in the isolated debug build on an
invented note. Three faults came up, all in the toolbar, and are fixed:

- **The style list showed a style the line did not have.** The host shows a style as soon as it is chosen, but in a
  cell a heading changes nothing, and the page reported the line only when it differed from its last report. The page
  now always reports after a toolbar command (`EditorTabs.format`).
- **Typing went nowhere after Escape closed the style list or the table size picker**, on any line, since the focus
  stayed on the toolbar. Both now give it back to the page when they close, chosen from or not.
- **A letter typed after a command in a cell once landed below the table.** The command took the focus from the cell's
  box, which closed and opened again, and the browser could move the cursor in between. `focusText` in `bindings.ts`
  leaves the focus in the box. It was seen once, in four tries, so the cause is read from a trace of the focus.

**Worked as built**, with nothing changed: a simulated composition in a cell and in a code block, committed, cancelled,
over a selection and with a pipe in it; an emoji in both; an image dropped on a cell, which goes below the table; code
copied with the Copy button and pasted in text, a code block and a cell; Read mode's copy with ticked tasks; and HTML
and PDF export after a tick, with every box read-only. Printing draws the page the PDF does, so it was not run apart.

**Still not tried:** a real input method, since this computer has only an English keyboard; picking from Windows' emoji
panel, which takes no simulated keys; and voice typing.

### 12.52 Long code on paper, dropped files, and every Markdown extension (2027-01-01)

Three gaps that a comparison with another viewer, mdviewer, turned up. The first two were seen in the app before they
were fixed.

- **Long code lines wrap on paper** (PRD EXP-4). GitHub's styles scroll a code block sideways, which paper cannot, so
  the end of a long line was missing from a print or PDF. The print rules in `document.css` now wrap code, breaking a
  word longer than the line, and leave math blocks and diagrams alone. Read mode still scrolls. An exported HTML file
  printed from a browser has none of these rules, and still cuts long lines off.
- **A file dropped outside the editor opens** (PRD OPEN-5). Two places take it, since the page is a native window that
  Avalonia sees no drop on. `Views/FileDrops.cs` takes drops on the window's own controls: the start screen, the title
  bar, the tab strip and the bars. `fileDrops.ts` takes them on the page, in every mode but the Markdown editor's, and
  sends an `openFiles` message with the files beside it, as `filesDropped` does (section 12.9), which the host reads
  as `FilesOpened`. `DroppedFiles` opens both, in the order dropped, so the last is shown. A picture dragged within the page carries a
  file too, and opens nothing. On Linux only the window's own controls can take files, since the page is given no
  paths (section 12.11); that has not been tried.
- **The Markdown editor's own drops are unchanged**: in Live Preview and Source a file is linked (PRD IMG-11), and a
  drop in the margin beside the text does nothing. In plain text, YAML and TOML, CodeMirror used to insert the dropped
  file's text; Matt chose that it opens in a tab, so `fileDrops.ts` takes the drop before CodeMirror sees it.
- **A dropped folder is refused** with a notice that says it is a folder. What else it could do is not decided.
- **`.mdown` and `.mkd` are Markdown everywhere.** They opened as Markdown already; now the Open dialog's filter, Open
  with and Default apps, links, wikilinks and note embeds know them too. `MarkdownNames` in `Adapter.Markdown` is the
  one list for the last three, and `MarkdownFiles` in the application stays the list for opening, since an adapter
  shows only its contracts. An update registers the two extensions, as an install does. `HeadingLinkWriter` still
  leaves only `.md` out of a wikilink, which is right: a wikilink with no extension finds only a `.md` note.

## 13. Dependencies

The latest stable versions on 2026-12-04, from NuGet and npm. Each is pinned to one exact version when its project is
created, re-checked then, and recorded in `CLAUDE.md`.

**.NET**

| Package | Version | License | Used by |
|---|---|---|---|
| Avalonia (and Avalonia.Desktop, Avalonia.Themes.Fluent) | 12.2.1 | MIT | Application |
| Avalonia.Controls.WebView | 12.1.2 | MIT | Application |
| Microsoft.Web.WebView2 | 1.0.4370.26 | BSD-3-Clause wording, in Microsoft's `LICENSE.txt` (read 2026-12-04) | Application (image route A) |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Application |
| Markdig | 1.6.0 | BSD-2-Clause | Adapter.Markdown |
| HtmlSanitizer | 11.0.75 | MIT | Adapter.Markdown |
| YamlDotNet | 18.1.2 (security fix, 2026-12-23) | MIT | Adapter.Markdown (front matter) |
| Tomlyn | 2.11.2 (latest, 2026-12-11) | BSD-2-Clause | Adapter.Markdown (TOML front matter) |
| TestableIO.System.IO.Abstractions | 23.1.0 | MIT | Adapters |
| Microsoft.Extensions.DependencyInjection, .Logging | 10.0.15, the line matching the .NET 10 runtime | MIT | All |
| Velopack, and its `vpk` tool to build the installer | 1.2.161 | MIT | Application (install hooks), Adapter.Updates; `vpk` in the release workflow |
| MSTest, Microsoft.Extensions.TimeProvider.Testing | 4.5.3, 10.11.1 (latest on the .NET 10 line, 2026-12-05) | MIT | Tests |

**Web**, shipped inside the app: the render assets in section 4.3, plus:

| Package | Version | License |
|---|---|---|
| codemirror | 6.0.2 | MIT |
| @codemirror/state | 6.7.6 | MIT |
| @codemirror/view | 6.44.2 | MIT |
| @codemirror/language | 6.13.1 | MIT |
| @codemirror/lang-markdown | 6.5.3 | MIT |
| @codemirror/commands | 6.11.2 | MIT |
| @codemirror/search | 6.7.3 | MIT |
| @lezer/markdown | 1.8.3 | MIT |
| @codemirror/lang-yaml | 6.1.3 (latest, 2026-12-11) | MIT |
| @codemirror/legacy-modes | 6.5.5 (latest, 2026-12-11), for TOML | MIT |
| @codemirror/lint | 6.9.8 (latest, 2026-12-11), for YAML and TOML problems | MIT |

**Copied artwork**, not a package: the formatting toolbar's eleven icons are the 20-pixel regular outlines of
Microsoft's Fluent UI System Icons (MIT), copied on 2026-12-06 into
`src/Markpad.Application.Desktop/Assets/Toolbar/ToolbarIcons.axaml`, with the license beside them. The build puts
that license in a `Licenses` folder beside the exe.

**Ported code**, not a package: `ExternalHtmlNormalizer` in `Adapter.Markdown`, which undoes what Word and Google
Docs write into a paste, is ported from Quill's clipboard normalizers (BSD-3-Clause), changed to work on AngleSharp's
DOM, on 2026-12-06. Its header carries Quill's notice, and `Licenses/quill.txt` carries the license, which the build
puts in the same `Licenses` folder.

**Web build and test tools**, not shipped: Node 26.14.0 (LTS), TypeScript 7.0.2 (Apache-2.0), Vite 8.4.1 (MIT),
Vitest 5.1.2 (MIT), and a JSON-schema-to-TypeScript generator chosen in milestone 5.

Every shipped dependency is permissive: MIT, BSD-2-Clause or BSD-3-Clause. None is copyleft, which keeps a
closed-source paid edition possible. Each new dependency's license is checked before it is pinned. Shipped builds
carry a `THIRD-PARTY-NOTICES.txt` that reproduces every shipped license.
