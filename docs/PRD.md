# Markpad: product requirements

Double-click a `.md` file in Explorer and Markpad opens it in under two seconds, rendered the way GitHub or Obsidian
would show it. You edit it right there, the way Obsidian's Live Preview works: the page looks finished, the Markdown
syntax appears only where the cursor is, and every keystroke goes straight into the Markdown text. Someone who has
never learned Markdown can edit a document without breaking it.

Markpad is also a plain-text editor for everything Notepad is used for, with tabs. Every tab survives a restart:
untitled notes that were never saved and unsaved edits are back, exactly as they were left, the next time Markpad
starts. Phase 1 ships on Windows, and on Linux for testers (Matt, 2026-12-08); the design keeps macOS possible
later.

| | |
|---|---|
| Status | Draft for review |
| Owner | Matt |
| Written | 2026-12-04 |
| Design | [SDD.md](SDD.md) |

## 1. Problem

Windows has no good default for Markdown. Notepad shows raw syntax, VS Code is a full IDE to start for one file, and
Obsidian wants a vault before it shows anything. People who keep notes in Obsidian or read READMEs from GitHub want
one small app that opens a file where it sits, renders it faithfully, and lets them fix a typo and save without
damaging the rest of the file.

People who don't know Markdown are shut out altogether. A raw `.md` file full of `#`, `**` and `[](...)` looks broken to
them, and editors that hide the syntax by converting to a rich-text model tend to rewrite the file on save.

Notes that never become files are the other gap. People keep a scratch tab open for weeks: a phone number, a
half-written email, a list of commands. An editor that asks "Save changes?" at every restart, or loses the tab after a
crash or a Windows update, trains them to keep that text somewhere worse.

## 2. Users

- **The reader.** Opens a README, a downloaded spec or a meeting note from Explorer or an email attachment. Mostly
  reads, sometimes copies a code block, occasionally prints or exports.
- **The note keeper.** Keeps Markdown notes in Obsidian, synced through OneDrive or Git. Opens a single note outside
  Obsidian and expects wikilinks, embeds and callouts to render, and expects Markpad to leave every byte it did not
  edit alone.
- **The writer.** Drafts documentation for a GitHub repository and wants to see what GitHub will show before
  pushing: tables, alerts, Mermaid diagrams and math.
- **The non-technical editor.** Has been handed Markdown files to keep up to date, such as a team handbook or website
  pages, and has never learned the syntax. Edits what looks like the finished page, uses a toolbar for bold, headings,
  links and images, and expects the file to come out the same as before apart from what they changed.
- **The developer keeping instructions for AI coding tools.** Maintains Markdown files such as `SKILL.md` under
  `.github/skills` or `.claude/skills`, often reached through junctions or symbolic links into a shared repository.
  Obsidian cannot see these, because it ignores folders whose names begin with a period. Expects Markpad to open,
  render and save them like any other note, with front matter intact and links between them working.
- **The scratch-tab keeper.** Uses an editor the way most people use Notepad: a dozen tabs, half of them never
  saved, some plain text and some Markdown. Expects every tab to be there tomorrow, after a reboot, without having
  answered a single prompt.

## 3. Principles

These settle disagreements about scope. A feature request that conflicts with one is declined by pointing here.

1. **The file is the document.** Markpad edits text and renders from text. It never rebuilds Markdown from a model,
   so opening a file and saving it without edits writes back the identical bytes: encoding, byte-order mark, line
   endings, final newline, trailing spaces and non-breaking spaces included. Live Preview (section 6.5) hides syntax
   on screen only; underneath, it is a text editor, and an edit changes exactly the characters it touches.
2. **Never lose work, including work never saved.** Saving is atomic. Untitled tabs and unsaved edits are kept on
   disk within seconds of typing and come back on the next start, after a quit, a crash or a Windows restart.
   Closing a single tab with unsaved changes asks. Every one of these is tested.
3. **Render what GitHub and Obsidian render.** Markpad supports GitHub Flavored Markdown and a named subset of
   Obsidian syntax (section 6.3), and invents no syntax of its own.
4. **Private.** Markpad sends nothing about the user or their documents anywhere: no telemetry, no diagram or math
   service. It goes online for two things only, each with a setting that turns it off: the check for a new version
   among its GitHub releases (section 6.13), and remote images in a document.
5. **Small and fast.** One window of tabs, few settings, quick to start. A setting is added only when two reasonable
   people would want different behavior. Markpad opens files up to 10 MB and says so plainly for anything larger,
   rather than opening a huge file slowly or crashing on it.

## 4. Phase 1 goals

1. Markpad is the handler for `.md` and `.markdown` on Windows 11, and a double-click opens the file rendered.
2. The rendered view matches GitHub for GitHub Flavored Markdown and matches Obsidian for the subset in section 6.3,
   checked against a fixture set of sample documents.
3. A user can edit in Live Preview, or in the Markdown source, then save, and export to HTML
   and PDF. A person who doesn't know Markdown can make the common edits (text, headings, lists, links, images, task
   checkboxes) in Live Preview without seeing or typing any syntax.
4. Every image a document references displays in the rendered view and survives HTML export, wherever the image
   file sits on disk.
5. Opening and saving an unedited file is byte-identical for every fixture, across UTF-8 with and without a
   byte-order mark, UTF-16, and LF and CRLF line endings.
6. Markpad opens `.txt` and `.log` files in a plain-text mode, in tabs. Restarting Windows with untitled and unsaved
   tabs open, then starting Markpad, brings every tab back with its text, cursor and scroll position.

## 5. Non-goals for phase 1

- **Rich-text WYSIWYG editing.** Editors that convert the file into a rich-text model end up regenerating the
  Markdown, rewriting lists, blank lines and spacing the user never touched. Live Preview is not that: it edits the
  text and only changes how the text is displayed.
- **A knowledge base.** No vault indexing, graph view, backlinks pane or note database. Markpad resolves links
  relative to the file it has open (section 6.3).
- **Files over 10 MB.** Markpad refuses them with a clear message (OPEN-10). Opening huge files well is a
  different product: streaming, partial loading, and different search.
- **Syntax highlighting for programming languages** in plain-text mode.
- **Plugins or scripting.**
- **Sync, accounts, cloud storage or image upload.**
- **A macOS release.** The architecture allows it; macOS is not built. Linux is published as an AppImage for
  testers (UPD-5) without Windows' shell integration: a second start opens a second window, and nothing is
  registered with the desktop.
- **Autosave.** Saving a file is always the user's deliberate action (Ctrl+S); unsaved work is kept safe by the
  session store instead (SESS-2). Saving on its own is what a cloud-hosted editor does, not a desktop app (Matt,
  2026-12-10).
- **Split views.** A tab shows one view of its document: Source mode shows the source alone, never with a rendered
  view beside it, and the window never splits into panes (Matt, 2026-12-09).
- **Paid features and licensing.** A paid edition may come later; nothing in phase 1 depends on it.
- **Vim key bindings, localization.** English only in phase 1, with user-facing strings kept in resources so
  translation is possible later. (Spell check was here until 2026-12-18, when Matt asked for it: EDIT-15.)

## 6. Requirements

Each requirement has an identifier, a priority, and a statement a tester can check. **Must** blocks the phase 1
release. **Should** is planned for phase 1 and can slip. **Could** is welcome if cheap.

### 6.1 Opening files

| Id | Priority | Requirement |
|---|---|---|
| OPEN-1 | Must | Double-clicking a `.md`, `.markdown`, `.mdown` or `.mkd` file in Explorer opens it in Markpad once Markpad is the chosen handler. |
| OPEN-2 | Must | Markpad registers itself per user, with no administrator rights, as a handler for `.md`, `.markdown`, `.mdown`, `.mkd`, `.txt` and `.log`, so it appears in Explorer's "Open with" list for each. |
| OPEN-3 | Must | A menu command opens Windows' default-apps page for Markpad, because Windows lets only the user choose the default. |
| OPEN-4 | Must | `markpad <path>` opens that file in a tab; `markpad` with no argument starts Markpad, or brings the running window to the front. |
| OPEN-5 | Must | File > Open, drag-and-drop of a file onto the window (on the Markdown editor, a dropped file is linked instead, IMG-11), and a recent-files list of the last 10 files. |
| OPEN-6 | Must | Opening a file adds a tab to the running Markpad window (section 6.7). Opening a file that is already open selects its tab. |
| OPEN-7 | Must | A Markdown file opens in the mode set by the `openMode` setting: `live` (Live Preview, the default), `read` (rendered, and read-only but for its tasks, NAV-9) or `source` (Markdown source). Other text files open in plain-text mode (section 6.6). |
| OPEN-8 | Must | Encoding is detected from the byte-order mark, then by validating UTF-8, then by falling back to the system ANSI code page. The detected encoding is shown in the status bar. |
| OPEN-9 | Should | A file that is not valid in the detected encoding opens read-only with a message, rather than being decoded lossily and then saved. |
| OPEN-10 | Must | A file larger than 10 MB is not opened. Markpad shows a message naming the file and its size, saying that Markpad opens files up to 10 MB. No tab is created. A file that grows past 10 MB while open keeps its tab, and reloading it is refused with the same message. |
| OPEN-11 | Must | A file that is not text (it contains zero bytes outside a UTF-16 encoding, or does not decode in any supported encoding) is not opened, with a message saying so, rather than being shown as garbage. |
| OPEN-12 | Must | Files in folders whose names begin with a period, such as `.github/skills` and `.claude/skills`, and in folders marked hidden, open, edit, save, link and resolve exactly like any other file. The File > Open dialog shows them. Nothing in Markpad skips a file or folder because of its name or hidden attribute, except the link index's short list of folders that hold no notes (`.git`, `.obsidian`, `.trash`, `node_modules`). |
| OPEN-13 | Must | A file reached through a junction or a symbolic link is read, watched and saved at its real location. Saving leaves the junction or link in place, still pointing at the saved file. |

### 6.2 Rendering: GitHub Flavored Markdown

The rendered view follows GitHub's appearance in light and dark, using the open-source `github-markdown-css`
stylesheet, which reproduces GitHub's styles.

| Id | Priority | Requirement |
|---|---|---|
| GFM-1 | Must | CommonMark plus GitHub's extensions: tables, task lists, strikethrough, autolinks, footnotes. |
| GFM-2 | Must | GitHub alerts: `> [!NOTE]`, `[!TIP]`, `[!IMPORTANT]`, `[!WARNING]`, `[!CAUTION]`. |
| GFM-3 | Must | Fenced code blocks highlighted by language, with a copy button. |
| GFM-4 | Must | Mermaid diagrams in fenced code blocks tagged `mermaid`, drawn locally. A diagram with a syntax error shows its source and the error. |
| GFM-5 | Must | Math: `$inline$`, `$$display$$` and fenced code blocks tagged `math`, drawn locally. |
| GFM-6 | Must | Heading anchors with GitHub's identifiers, so `[link](#some-heading)` scrolls to the heading. |
| GFM-7 | Must | Images display as section 6.4 requires. |
| GFM-8 | Must | Front matter is not rendered as text: YAML between `---` lines, and TOML between `+++` lines as Hugo writes it. It is shown as a collapsible properties table at the top. |
| GFM-9 | Must | Raw HTML in the document is sanitized: scripts, event handlers, forms and embedded frames are removed. Document content never runs script. |
| GFM-10 | Should | Emoji shortcodes such as `:tada:`. |
| GFM-11 | Should | Remote images (`https://`) load unless the `allowRemoteImages` setting is `false`. |

### 6.3 Rendering: the Obsidian subset

| Id | Priority | Requirement |
|---|---|---|
| OBS-1 | Must | Wikilinks: `[[Note]]`, `[[Note\|label]]`, `[[Note#Heading]]`. A link that resolves opens the target in Markpad; one that does not is styled as unresolved. |
| OBS-2 | Must | Link resolution: a path relative to the document's folder first, then by file name anywhere under the vault root. The vault root is the nearest ancestor folder that contains `.obsidian/`; with no vault, only the document's folder is searched. Unlike Obsidian, folders whose names begin with a period are searched (OPEN-12). |
| OBS-3 | Must | Image embeds: `![[picture.png]]` and `![[picture.png\|300]]` (width). |
| OBS-4 | Must | Callouts: `> [!type] Title`, with the types Obsidian defines and their aliases. A `-` or `+` after the type makes the callout collapsed or expanded by default. An unknown type renders as a note. |
| OBS-5 | Must | Highlights: `==text==`. |
| OBS-6 | Must | Comments: `%%text%%`, inline and block, are not rendered. |
| OBS-7 | Should | Note embeds: `![[Note]]` and `![[Note#Heading]]` render the target inline, at most three levels deep, with a visible marker when a cycle or the depth limit stops it. |
| OBS-8 | Should | Tags: `#tag` and `#nested/tag` render as tags, never as headings. |
| OBS-9 | Could | Block references: `^block-id` markers are hidden, and `[[Note#^block-id]]` scrolls to the block. |

### 6.4 Images

Images are a core feature, not a detail of rendering. Goal 4 depends on this section.

| Id | Priority | Requirement |
|---|---|---|
| IMG-1 | Must | Every image reference resolves: Markdown `![alt](path)` and reference-style images, HTML `<img src>`, each address in a `srcset` of an `<img>` or of a `<picture>`'s `<source>`, and Obsidian `![[file]]`. Paths may be relative to the document (including `..`), absolute Windows paths, or `file:///` URLs, and may contain spaces or percent-encoding. |
| IMG-2 | Must | In an Obsidian vault, a bare file name resolves the way Obsidian resolves it (OBS-2), so images in the vault's attachment folder display. |
| IMG-3 | Must | PNG, JPEG, GIF (animated), WebP, SVG, AVIF, BMP and ICO display. An SVG displays as an image and never runs script. |
| IMG-4 | Must | A missing or unreadable image shows a placeholder naming the path that failed. |
| IMG-5 | Must | Replacing an image file on disk updates the rendered view within 2 seconds, without reloading the document. |
| IMG-6 | Must | Size hints apply: Obsidian's `\|300` and `\|300x200`, and HTML `width` and `height` attributes. |
| IMG-7 | Must | The rendered view can read only the image files the document references. Nothing in a document can make Markpad hand any other file to the page. |
| IMG-8 | Must | A document with 200 images opens as fast as one with none: images load as they scroll into view. A 10 MB image displays within 1 second of coming into view. |
| IMG-9 | Should | Pasting an image saves it in the attachment folder and inserts a relative link. The attachment folder is a setting (default: an `assets` folder beside the document); in an Obsidian vault, the vault's own attachment setting applies. A pasted image is saved as PNG. |
| IMG-10 | Should | Clicking an image opens it full size, with zoom. |
| IMG-11 | Should | A file dropped into the editor, or picked with the Image button, is linked where it is, by a relative path from the document (a `file:///` address on another drive), and never copied, so no second copy of it is made. Any type of file can be dropped: an image is linked to show, on a line of its own with the cursor below it so it shows at once, and any other file is linked by its name. |

### 6.5 Editing

| Id | Priority | Requirement |
|---|---|---|
Three modes share one document. Ctrl+E switches between Live Preview and Read; a menu command and a shortcut switch to
Source.

**Live Preview**

| Id | Priority | Requirement |
|---|---|---|
| LIVE-1 | Must | Live Preview shows the document rendered, except where the cursor or selection is: there, that line's Markdown syntax appears so it can be edited. Moving away renders it again. Typing edits the Markdown text directly. |
| LIVE-2 | Must | Rendered in place, with syntax hidden away from the cursor: headings, bold, italic, strikethrough, highlights, inline code, links, wikilinks, tags, quotes, callouts, lists, horizontal rules and fenced code with highlighting. Comments stay hidden. |
| LIVE-3 | Must | Images, tables, math, Mermaid diagrams, front matter and note embeds render as whole blocks. Clicking a block, or moving the cursor into it, shows its source for editing, except a table, whose cells are edited in place (LIVE-13), and front matter's properties. Fenced code is edited where it is (LIVE-14). |
| LIVE-4 | Must | Task checkboxes are clickable and toggle `[ ]` and `[x]` in the text. Ctrl+click on a link follows it. |
| LIVE-5 | Must | An edit changes only the characters it touches (principle 1). Typing a word in a paragraph changes that paragraph's line and nothing else in the file. |
| LIVE-6 | Must | Live Preview and Read mode render a document identically, apart from the line being edited. Both come from the same parser. |
| LIVE-7 | Must | A formatting toolbar and the right-click menu offer bold, italic, heading level, bullet list, numbered list, task list, quote, link, image, table and code block, so no syntax has to be typed. Each inserts or removes ordinary Markdown. |
| LIVE-8 | Should | Inside a table, Tab and Shift+Tab move between cells; commands add and remove rows and columns. Only the table being edited is realigned. |
| LIVE-9 | Should | Typing Markdown shortcuts still works for people who know them: `# ` starts a heading, `- ` a list, `**` around a word makes it bold. |
| LIVE-10 | Should | Typing `/` at the start of an empty line lists blocks to insert: heading, bullet, numbered and task list, quote, callout, code block, math block, Mermaid diagram, table, image and horizontal rule, narrowed by the letters typed after it. Choosing one replaces the `/` and those letters with the block's ordinary Markdown, as LIVE-7's commands do. A `/` inside code stays text. Live Preview only. |
| LIVE-11 | Should | Inside a table, the right-click menu's Row and Column submenus add a row above or below and a column left or right, remove either, and align a column left, center or right; choosing a column's alignment again takes it off. Delete table removes the whole table. |
| LIVE-12 | Should | The toolbar's Table button opens a size picker, a grid of up to 8 columns by 8 rows: pointing at a cell marks a table from the top left to it, and a click inserts a table that size, its top row the header. The arrow keys move the corner and Enter inserts. The slash menu and the right-click menu still insert two columns and one row. |
| LIVE-13 | Should | A table stays drawn while its cells are edited. Clicking a cell, or moving the cursor into it with the arrow keys, edits that cell's Markdown in place. Tab and Shift+Tab move between cells, Enter goes to the cell below, and Escape puts the cell's text back. A `</>` button at the table's top right corner, or Ctrl+/, shows the whole table's source until the cursor leaves it, and so does Find when it finds text in a table. A table whose pipes line up is kept lined up; in any other only the cell changes. |
| LIVE-14 | Should | A code block is edited where it is: a click puts the cursor on the character clicked, and the block keeps its box and its syntax colors while it is typed in. Its fence lines show only while the cursor is in it, so its language can be changed, and a Copy button shows in its corner while the mouse is over it, as in Read mode (NAV-8). Mermaid diagrams and math still show their source. |

**Source mode and common editing**

| Id | Priority | Requirement |
|---|---|---|
| EDIT-1 | Must | Source mode shows the Markdown with syntax highlighting. (A rendered view beside it was dropped on 2026-12-09: no split views, section 5.) |
| EDIT-2 | Must | Live Preview's rendering updates after typing pauses, within 300 ms for a 100 KB document. In every mode, typing never waits for rendering. |
| EDIT-3 | Must | Line numbers (toggle, source mode) and word wrap (toggle). |
| EDIT-4 | Must | Find and replace in Live Preview and source modes: match case, whole word, regular expression. |
| EDIT-5 | Must | Undo and redo grouped by typing burst. Undo with an empty history does nothing. |
| EDIT-6 | Must | Formatting commands with shortcuts: bold, italic, inline code, link, heading levels 1 to 6, bullet list, numbered list, task list, quote, code block. Each wraps the selection or the word at the caret, and toggles off when applied twice. |
| EDIT-7 | Should | Enter in a list item continues the list; Enter on an empty item ends it. Tab and Shift+Tab indent and outdent list items. |
| EDIT-8 | Should | Switching modes keeps the same part of the document in view. (Scrolling a rendered view beside the source was dropped with it on 2026-12-09, section 5.) |
| EDIT-9 | Should | Status bar: line and column, word count (of the selection when there is one), encoding, line endings. |
| EDIT-10 | Could | The encoding and line endings in the status bar each open a menu that changes what the next save writes, which marks the document modified: UTF-8 with or without a byte-order mark, UTF-16, or the system's code page; CRLF or LF on every line, or for the first new line of a text that has no line breaks, which alone does not mark it modified. The text is never changed, and a save the chosen encoding cannot hold is refused. Built 2026-12-18. |
| EDIT-11 | Should | Typing a link to a heading suggests the document's headings, in document order, narrowed by what is typed: after `](#` in a Markdown link, the anchor the rendered page gives the heading; after `[[#` in a wikilink, the heading's text. |
| EDIT-12 | Should | Typing `*`, `_`, `` ` ``, `~` or `=` while text is selected wraps the selection in that character and keeps it selected, so typing it twice gives `**bold**`, `~~struck~~` or `==highlighted==`. Inside code, or with nothing selected, the character is typed as usual. Live Preview and Source modes. |
| EDIT-13 | Should | Typing a colon and two characters of an emoji shortcode, as `:seed`, lists the shortcodes that match with their emoji, in Live Preview and Source mode; choosing one writes the whole shortcode, as `:seedling:`. The list is the renderer's own, so every suggestion renders as its emoji. A colon after a word or a digit, as in `10:30`, and a colon in code suggest nothing. |
| EDIT-14 | Should | Typing a language after the fence that opens a code block, as ```` ```py ````, lists the languages whose names start with it, each with its own name, in Live Preview and Source mode; choosing one writes it. The list is the languages Read mode highlights or draws, aliases included. A closing fence, and a fence with nothing typed after it, list nothing, so Enter after ```` ``` ```` starts the block's first line. |
| EDIT-15 | Should | Spell checking in Live Preview and Source mode, on Windows, in Windows' display language: misspelled words in prose are underlined in red as a document opens and as it is edited, but never code, addresses, front matter or Obsidian's syntax. A right-click on a misspelled word puts up to five suggestions and Add to dictionary at the top of the right-click menu. A setting turns it off. Added 2026-12-18. |
| EDIT-16 | Could | The encoding menu in the status bar can reopen the file in another encoding, for a file read in the wrong one: UTF-8, UTF-16, or one of the common older code pages. The file is read again and never changed; edits are asked about first. The tab keeps to that encoding when the file changes on disk and after a restart. Added 2026-12-22. |
| EDIT-17 | Could | Settings choose what a new file is saved as: UTF-8, UTF-8 with a byte-order mark or UTF-16 in either byte order, and CRLF or LF. The default is UTF-8 with CRLF. A file that is opened keeps its own encoding and line endings; one with no line breaks takes the chosen ending for its first. Added 2026-12-23. |

### 6.6 Plain text

| Id | Priority | Requirement |
|---|---|---|
| PLAIN-1 | Must | `.txt`, `.log` and any other text file without a Markdown extension open in plain-text mode: the editor only, no rendering, no Live Preview, no Markdown coloring. Markdown syntax in a plain-text file stays as typed. |
| PLAIN-2 | Must | The status bar switches a tab between plain text and Markdown. The switch changes how the tab is shown, never the file, and is remembered for that tab across restarts. |
| PLAIN-3 | Must | Everything in section 6.8 applies to plain text: encoding, line endings, atomic saves, external changes. |
| PLAIN-4 | Must | Find and replace (EDIT-4), go to line (Ctrl+G), word wrap, and editor font and zoom. |
| PLAIN-5 | Should | Print a plain-text tab in the editor's font, with the file name and page numbers in the footer. |
| PLAIN-6 | Should | `.yml` and `.yaml` files open in YAML mode and `.toml` files in TOML mode: the editor with the syntax colored, and YAML indented with spaces only. The status bar switches such a tab between its own mode and plain text, never Markdown. Open and Save As list both types, and Windows lists Markpad in their "Open with", never as their default program. |
| PLAIN-7 | Should | A YAML or TOML tab shows where its text breaks the format's syntax, as the parsers that read front matter judge it: an underline, a mark beside the line, the parser's message on hover, and a count in the status bar. Typing and saving are never refused for a problem. |
| PLAIN-8 | Should | The status bar's count of problems opens a list of them under the editor, each with its line; choosing one goes to it, and Ctrl+Shift+M opens or closes the list. F8 goes to the next problem and Shift+F8 to the previous one, showing its message. |

### 6.7 Tabs and sessions

The session is every open tab, saved or not. Markpad keeps it on disk continuously, so quitting, crashing, and
restarting Windows all end the same way: the next start puts every tab back.

| Id | Priority | Requirement |
|---|---|---|
| TAB-1 | Must | One window holds every open document as a tab. A tab shows the file name, or the first words of an untitled tab's text, with a dot when it has unsaved changes and the full path as a tooltip. The tab keeps its width; the document bar shows the folder the file is in before its title, and the folder above it too when another open tab's file of the same name is in a folder of the same name, never more than two folders. |
| TAB-2 | Must | Ctrl+N opens a new untitled tab in the mode set by the `newTabMode` setting (`markdown`, the default, or `plain`). Ctrl+W closes a tab, Ctrl+Tab and Ctrl+Shift+Tab move between tabs, and dragging reorders. (Middle-click to close was dropped on 2026-12-10.) |
| TAB-3 | Dropped | Ctrl+Shift+T reopening the last closed tab was dropped (Matt, 2026-12-09). |
| TAB-4 | Could | Dragging a tab out of the window opens it in a second window. |
| SESS-1 | Must | Quitting Markpad never asks to save. Every tab is restored on the next start: saved files, files with unsaved edits, and untitled tabs, each with its text, mode, cursor position and scroll position, in the same order, with the same tab selected. |
| SESS-2 | Must | Unsaved text reaches the session store on disk within 2 seconds of the last keystroke. A crash, a power cut or a forced Windows restart loses at most those 2 seconds. |
| SESS-3 | Must | An untitled tab keeps its text indefinitely without ever being saved to a file. Only the user's choice to save gives it a file name. |
| SESS-4 | Must | Closing a single tab that has unsaved changes asks Save, Don't Save, or Cancel. It is the only prompt about unsaved work. Closing an empty untitled tab never asks. |
| SESS-5 | Must | On restore, a file changed on disk since Markpad last read it follows SAVE-5: a tab without unsaved edits shows the new contents; a tab with unsaved edits keeps them and shows the Reload or Keep Mine bar. A file that is gone follows SAVE-8. |
| SESS-6 | Must | Restoring many tabs does not slow startup. Only the selected tab loads at start; each other tab loads the first time it is selected. With 50 tabs restored, startup meets QUAL-1. |
| SESS-7 | Must | The session store lives in the user's local application-data folder and nowhere else. It is never synced or sent anywhere, and the documentation says where it is, because it holds text the user never saved. |
| SESS-8 | Must | The `restoreSession` setting (on by default) turns session restore off. When it is off, quitting asks about each tab with unsaved changes, and untitled tabs are not kept. |
| SESS-9 | Should | Markpad registers with Windows to be restarted after a Windows update or restart, so the tabs come back without the user starting it, for users who turned that Windows setting on. |

### 6.8 Saving and file safety

| Id | Priority | Requirement |
|---|---|---|
| SAVE-1 | Must | Save, Save As. Saving writes to a temporary file in the same folder, then replaces the original, so a failed save never leaves a truncated file. |
| SAVE-2 | Must | Saving keeps the file's encoding, byte-order mark, line endings and final newline exactly as they were opened. |
| SAVE-3 | Must | A document is modified only when its text differs from the text last loaded or saved. Opening a file never marks it modified. Undoing back to the saved text clears the mark. |
| SAVE-4 | Must | Closing a tab with unsaved changes asks, as SESS-4 says; quitting does not ask, as SESS-1 says. Quitting waits for every save and every session-store write to finish before exiting. |
| SAVE-5 | Must | Markpad watches each open file. A change on disk to an unmodified document reloads it silently, keeping the scroll position. A change to a modified document shows a bar offering Reload or Keep Mine. |
| SAVE-6 | Must | Markpad ignores change notifications caused by its own saves, and compares content before reacting, so cloud-sync tools touching timestamps (OneDrive, Dropbox) raise no false alarms. |
| SAVE-7 | Must | After a crash, the next start restores every tab as SESS-1 and SESS-2 describe, with no extra prompt. |
| SAVE-8 | Must | A file deleted or renamed while open keeps its tab and text; the tab says the file is gone, and Save becomes Save As. |
| SAVE-9 | Dropped | An autosave setting was dropped (Matt, 2026-12-10): saving is a deliberate action, section 5. |

### 6.9 Navigation and reading

| Id | Priority | Requirement |
|---|---|---|
| NAV-1 | Must | An outline panel lists the document's headings; clicking one scrolls both views to it. The panel highlights the heading in view. It is hidden until a button in the title bar shows it, and stays as the user last left it. |
| NAV-2 | Must | Find in the rendered view (Ctrl+F in read mode). |
| NAV-3 | Must | Links: `#anchor` scrolls; a relative link to a `.md` file opens it in Markpad; any other link opens in the default browser or handler after the user confirms the target address. |
| NAV-4 | Should | Zoom the rendered view (Ctrl+plus, Ctrl+minus, Ctrl+0), remembered across sessions. |
| NAV-5 | Should | Click a Mermaid diagram to open it in a zoom-and-pan viewer. |
| NAV-6 | Should | The folder the file is in, in the document bar, is a link: clicking it shows that folder's folders and files in place of the page, folders first, each by name. A folder opens its list; a file opens in a tab, or selects the tab that shows it. The bar shows the listed folder after the folder it is in, which is a link that goes up. Clicking a tab, or Escape, shows the page again. |
| NAV-7 | Should | Right-clicking a heading in the outline offers Copy link to heading, which copies a link to it in the document's own link style: a wikilink, `[[Note#Heading]]`, in an Obsidian vault, and otherwise a Markdown link to the file and the heading's anchor. |
| NAV-8 | Should | In Read mode, a code block shows a Copy button while the mouse is over it, which copies its text, and a Mermaid diagram shows Copy image, which copies it as a PNG image in light colors on white. |
| NAV-9 | Should | In Read mode, a click on a task's checkbox, or Space on it, turns `[ ]` into `[x]` and back in the text, as LIVE-4 does: one character's edit, which undo, saving and the modified dot treat as any other. Checkboxes in front matter, raw HTML and embedded notes stay read-only, as does the rest of Read mode. |

### 6.10 Export and print

| Id | Priority | Requirement |
|---|---|---|
| EXP-1 | Must | Export to HTML in two forms: one self-contained file with images, styles and scripts embedded; or an HTML file beside a folder holding its images and assets. Both look the same as the rendered view and work offline. |
| EXP-2 | Must | Every local image the document references is in the export: embedded in the single file, or copied into the folder with the links rewritten to match. Remote images stay as links. |
| EXP-3 | Must | HTML export needs no window and no browser control. It runs from the same renderer as the screen, in plain .NET code, so a command-line tool or another program can call it. |
| EXP-4 | Must | Print, and export to PDF, from the rendered view. PDF needs a browser engine, so it is the one export that requires the app. |
| EXP-5 | Should | Copy the rendered view, or a selection of it, as rich text for pasting into email or a word processor. |
| EXP-6 | Dropped | `markpad export <file.md> <output.html>` from a command line was dropped (Matt, 2026-12-19): export stays in the window. |
| EXP-7 | Should | The notice that an HTML or PDF export finished offers Open, which opens the exported file in its default app. |

### 6.11 Appearance and settings

| Id | Priority | Requirement |
|---|---|---|
| UI-1 | Must | Light and dark themes follow Windows by default; a setting forces either. |
| UI-2 | Must | Settings live in one JSON file in the user's application-data folder, with a JSON schema. A settings window covers the common options; the file covers the rest. |
| UI-3 | Must | An invalid value in the settings file falls back to its default for that key only, and Markpad reports which keys it ignored. A settings file that is not valid JSON is kept untouched, and Markpad runs with defaults until it is fixed. |
| UI-4 | Should | Editor font family and size. |
| UI-5 | Dropped | A user stylesheet applied to the rendered view was dropped (Matt, 2026-12-19): Read mode keeps Markpad's own styles. |

### 6.12 Quality

| Id | Priority | Requirement |
|---|---|---|
| QUAL-1 | Must | Starting by double-click and showing a rendered 100 KB document takes under 2 seconds on a typical Windows 11 laptop. With Markpad already running, a double-clicked file is in its tab within 0.5 seconds. |
| QUAL-2 | Must | Any file up to 10 MB opens and scrolls without the window freezing. Above a size threshold (1 MB by default), a Markdown file opens in source mode, Live Preview is unavailable, the rendered view updates only on request, and the status bar says why. |
| QUAL-6 | Should | Starting by double-click and showing a 100 KB plain-text file takes under 1 second. |
| QUAL-3 | Must | Every command is reachable from the keyboard. The editor, the rendered view and the outline work with Windows Narrator. Contrast meets WCAG 2.2 AA in both themes. |
| QUAL-4 | Must | Markpad writes a local log file and nothing else about the user. No telemetry. |
| QUAL-5 | Must | The installer and app need no administrator rights, and the app runs on a Windows 11 machine with no .NET installed. |

### 6.13 Releases and updates

Matt's decision (2026-12-05): releases come only from a GitHub Actions workflow, and an installed Markpad keeps
itself up to date from the repository's GitHub releases, in phase 1.

| Id | Priority | Requirement |
|---|---|---|
| UPD-1 | Must | An installed Markpad looks for a newer release among the repository's GitHub releases shortly after it starts and then once a day, while the `checkForUpdates` setting is on, which it is by default. The request carries nothing about the user or their documents. |
| UPD-2 | Must | Check for updates, in the window menu, looks whatever the setting says, and tells the user what it found: an update, that Markpad is the latest version, that this copy cannot update itself because the installer did not install it, or that the check failed. |
| UPD-3 | Must | A newer release downloads in the background, then a notice says it is ready and offers Restart to update. Restarting quits Markpad as its Close button does, keeping or asking about unsaved tabs, installs the update, and starts Markpad again. |
| UPD-4 | Must | An update the user does not restart for installs when Markpad next quits, without asking. A check or a download that fails never interrupts the user; the next check tries again. |
| UPD-5 | Must | A release is built, tested, versioned, tagged and published by a GitHub Actions workflow that Matt runs, never from a developer's machine. It publishes the Windows installer and the Linux AppImage, each with its update packages. |

## 7. Lessons from prior art

Two MIT-licensed Markdown editors were reviewed on 2026-12-04 for what to adopt and what to avoid. No code was taken
from either.

**[MarkText](https://github.com/marktext/marktext)** (Electron, real-time WYSIWYG):

- Its editor keeps a block model and writes Markdown back out on save. Its longest-running complaint is files
  reformatted on open and save: list markers, indentation and blank lines changed, and whole-file diffs in Git.
  Principle 1 and SAVE-2 exist because of this.
- Data-loss reports cluster around undo with an empty history, closing without a prompt, and autosave combined with
  reformatting. SAVE-3, SAVE-4 and EDIT-5 answer them, and Markpad has no autosave (section 5).
- Large files and a big table froze the app, including when an accessibility client was running. QUAL-2 sets a
  target and QUAL-3 includes Narrator.
- It draws one diagram type through a remote server by default. Principle 4 rules that out.
- It added a read-only reading mode late, on request. Markpad has one from the start (OPEN-7).

**[MarkEdit](https://github.com/MarkEdit-app/MarkEdit)** (native macOS shell around a web editor, no preview):

- It writes its goals and non-goals down and points feature requests at them. Sections 3 and 5 do the same.
- It edits with CodeMirror 6 inside the system's web view, with a typed message bridge between the native app and
  the editor. Markpad uses the same editor, for Live Preview.
- Its most-requested feature is a built-in preview, which it declines on principle. For a viewer-first app the
  rendered view is the product.
- Its worst bugs are save-path freezes and false "changed by another app" alerts on OneDrive-synced files. SAVE-1,
  SAVE-4 and SAVE-6 target those directly.
- It detects and keeps encoding and line endings from a short list of encodings, backed by fixture tests. OPEN-8 and
  SAVE-2 follow that.
- Advanced settings live in a schema-validated JSON file, but one bad value rejects the whole file. UI-3 rejects only
  the bad key.

**Obsidian.** Its source is not public; this is about its behavior.

- Its Live Preview, which hides syntax away from the cursor while editing plain text, is what makes Markdown usable
  by people who don't know it. Section 6.5 builds the same idea on CodeMirror 6.
- It ignores every folder whose name begins with a period, so it cannot open or link to files under `.github` or
  `.claude`. OPEN-12 makes those ordinary files in Markpad.

**Plain-text editors.** Their source was not reviewed; this is about behavior people know.

- Notepad++ keeps untitled and unsaved tabs across restarts without asking, and users treat that as its best feature.
  Section 6.7 makes it a requirement.
- Plain editors that open any file size, however large, are the ones that freeze or crash on a big log. Markpad sets
  a 10 MB limit and says so (OPEN-10) instead.

## 8. Release criteria for phase 1

- Every **Must** requirement passes, by automated test where the requirement is testable without a window and by
  the manual checklist in the SDD otherwise.
- The round-trip fixture suite (goal 5) and the image fixture suite (goal 4) pass.
- Scripted Live Preview edit sessions change only the lines they edit (LIVE-5).
- Someone who has never used Markdown completes a set of common edits in Live Preview (a heading, a list, a link, an
  image, a task checkbox) without help, and the saved file differs only where they edited.
- Installing on a clean Windows 11 machine, choosing Markpad as the default, and double-clicking a sample file works
  end to end.
- A copy installed from one release finds the next release, downloads it, and is running it after a restart.
- With a mix of saved, modified and untitled tabs open, in both plain text and Markdown, ending the Markpad process
  forcibly and then restarting Windows loses no text beyond the 2 seconds SESS-2 allows, and every tab comes back.

## 9. Open questions

Decisions Matt owns. Each has a recommendation; the SDD assumes the recommendation until decided.

| # | Question | Recommendation |
|---|---|---|
| 1 | Default open mode for double-click: Live Preview or Read? | Live Preview (OPEN-7). It reads like the rendered page, so a reader loses nothing, and it is the feature that brings non-technical users in. Undo and no autosave make a stray keystroke harmless. |
| 2 | How phase 1 is installed: a zip with an in-app "register" command, an installer with updates (Velopack), or MSIX? | Velopack: per-user install, no administrator rights, and an update path later. Decided 2026-12-05: Velopack, with releases from GitHub Actions and updates in phase 1 (section 6.13). |
| 3 | Load remote images by default? | Yes, matching GitHub and Obsidian, with the setting to turn it off (GFM-11). |
| 4 | When does Markpad offer itself as the default for `.txt`? | Once QUAL-6 (plain text under 1 second from a cold start) is met. Until then Markpad is in "Open with" for `.txt` (OPEN-2), and the default-apps command offers `.md` only. |
