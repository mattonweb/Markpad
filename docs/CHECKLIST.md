# Markpad manual checklist

The checks that need a person and a real Windows machine: what the automated tests cannot reach (`docs/SDD.md`
section 9, the "Whole app" row) and the release criteria in `docs/PRD.md` section 8. Run it before each release, on a
clean machine, and record the result at the end.

## Before starting

- **A clean machine**: Windows 11, signed in as a **standard user** (not an administrator), with no .NET installed,
  no earlier Markpad, and no other Markdown editor set as the default. A virtual machine restored to a fresh snapshot
  is enough. Note the processor, memory and disk for the timings.
- **The installer**: `MarkpadApp-win-Setup.exe` from the newest release on the repository's GitHub Releases page,
  which the release workflow published (CONTRIBUTING.md, "Releases"). For the update checks, an earlier release's installer
  too.
- **Sample files**, invented and with nothing private in them, in an ordinary folder:
  - `sample.md`, about 100 KB, with headings, a table, a callout, math, highlighted code, a Mermaid diagram, task
    boxes, and an image in the same folder;
  - `notes.txt`, about 100 KB of plain text, and `server.log`, a few lines;
  - `big.md`, just under 10 MB, and `huge.md`, just over it;
  - a copy of `sample.md` in a OneDrive-synced folder, if the machine has OneDrive;
  - a folder `.claude\skills\demo` holding a short `SKILL.md`, and a directory junction to it made with
    `mklink /J linked C:\path\to\.claude\skills\demo`.

## Install (PRD QUAL-5)

- [ ] Running `MarkpadApp-win-Setup.exe` shows the SmartScreen warning, since the installer is not signed. "More
  info", then "Run anyway", installs it. No administrator prompt appears at any point.
- [ ] Markpad starts when the installer finishes. It is installed in `%LOCALAPPDATA%\MarkpadApp`.
- [ ] The Start menu has a Markpad shortcut, and it starts Markpad. There is no desktop shortcut.
- [ ] `MarkpadApp-win-Setup.exe`, the shortcut, the taskbar button, Alt+Tab and a `.md` file opened with Markpad all
  show the document icon: a page with a folded corner and a blue band holding a `#`.
- [ ] Explorer's "Open with" for a `.md`, `.markdown`, `.mdown`, `.mkd`, `.txt` and `.log` file lists Markpad,
  without having started Markpad from its window menu (the install hook registered it, PRD OPEN-2).
- [ ] Settings > Apps > Default apps lists Markpad, for `.md`, `.markdown`, `.mdown` and `.mkd` only (PRD open question
  4).

## Opening files (PRD OPEN-2 to OPEN-6, OPEN-10)

- [ ] The window menu's "Make Markpad the default app…" opens Default apps at Markpad (PRD OPEN-3). Choosing
  Markpad for `.md` there, then double-clicking `sample.md` in Explorer, opens it in Live Preview, rendered. This is
  the release criterion in PRD section 8.
- [ ] With Markpad running, double-clicking another file opens it as a tab in the same window, which comes to the
  front. Double-clicking a file that is already open selects its tab (PRD OPEN-6).
- [ ] `notes.txt` and `server.log` open from "Open with" as plain text.
- [ ] `big.md` opens and scrolls without the window freezing (PRD QUAL-2). `huge.md` is refused with a message that
  names it and its size, and no tab is created (PRD OPEN-10).
- [ ] The copy in the OneDrive folder opens, edits and saves; OneDrive syncs it, and Markpad reports no outside
  change for its own save.
- [ ] `SKILL.md` opens through File > Open, which shows the `.claude` folder, and through the junction. Saving through
  the junction changes the real file, and the junction is still there (PRD OPEN-12, OPEN-13).

## Startup timing (PRD QUAL-1, QUAL-6; `docs/SDD.md` section 3.1)

Restart Windows first, so nothing is in memory. Time each from the double-click to the document on screen, with a
stopwatch or a screen recording, and note the first start after restarting apart from the others.

- [ ] `sample.md`, with Markpad not running: under 2 seconds, measured 3 times.
- [ ] `sample.md`, with Markpad running: in its tab within 0.5 seconds.
- [ ] `notes.txt`, with Markpad not running: under 1 second is the goal (a Should, PRD QUAL-6). Record the time
  either way; PRD open question 4 waits on it.

## Editing

- [ ] **Someone new to Markdown**, with no help, makes a heading, a list, a link, an image and a task checkbox in
  Live Preview, and saves. The saved file differs from the original only where they edited (PRD section 8).
- [ ] **IME input**: with the Japanese IME (or another that composes), typing in Live Preview, Source mode and a
  plain-text tab shows the composition in place and commits the right characters.
- [ ] **Narrator**, in Read mode, Live Preview, Source mode, a plain-text tab and the outline: it reads the text and
  the controls' names, and every command can be reached from the keyboard (PRD QUAL-3).

## Printing and PDF (PRD EXP-4)

- [ ] Export as PDF writes one PDF with the image, the table, the callout, the math, the code, the diagram and the
  task boxes, on white paper, with the title, date and page number in the margins, in both themes.
- [ ] Print (Ctrl+P) opens the print dialog with the same preview, and prints on a real or a PDF printer.

## Sessions (PRD SESS-2, SESS-9)

- [ ] Open a saved file and change it, open a second file unchanged, and make an untitled tab with text, in both
  Markdown and plain text. Wait 2 seconds, end `Markpad.exe` in Task Manager, then restart Windows. Starting
  Markpad brings back every tab, in order, with its text.
- [ ] With "Automatically save my restartable apps and restart them when I sign back in" on (Settings > Accounts >
  Sign-in options), restarting Windows with Markpad open starts it again with its tabs.

## Updates (PRD UPD-1 to UPD-4)

Install an earlier release first, so a newer one exists.

- [ ] About 10 seconds after Markpad starts, a notice says the newer version is ready, with Restart to update.
- [ ] With an unsaved untitled tab open, Restart to update closes Markpad, which starts again on the newer version
  with the tab and its text. Check for updates then says it is the latest version.
- [ ] Install the earlier release again, wait for the notice, dismiss it, and quit. The next start is the newer
  version, and Markpad was not started by the installer in between.
- [ ] With Windows offline, Check for updates says it could not check; with the "Look for a new version" setting
  off, no notice appears at startup, and Check for updates still works.
- [ ] Open with and Default apps still point at Markpad after an update.

## Uninstall

- [ ] Settings > Apps > Installed apps > Markpad > Uninstall removes it, with no administrator prompt. The Start menu
  shortcut and `%LOCALAPPDATA%\MarkpadApp` are gone.
- [ ] "Open with" for `.md`, `.txt` and `.log` no longer lists Markpad, and Default apps no longer lists it. Another
  program that was in "Open with" for those types is still there.
- [ ] `%LOCALAPPDATA%\Markpad` (the saved session, the recent files and WebView2's profile) and
  `%APPDATA%\Markpad\settings.json` are still there, so installing again brings the tabs and settings back. Deleting
  them by hand is the user's choice.

## Result

Record the date, the Markpad version, the machine, each timing, and every check that failed with what happened.
