# Backlog

Work agreed on but not started, newest first. When an item is done, remove it here and record it where the work
lands (`docs/SDD.md` section 12 for the app).

## Edit code blocks where they are in Live Preview

Added 2026-12-26, to follow the table cells (`docs/SDD.md` section 12.47). Matt agreed to it in place of a `</>`
button, since a code block's text already is its source.

- A click puts the cursor on the character clicked; today it goes to the start of the block's source.
- The block keeps its box and its syntax colors while it is edited.
- The fence lines show only while the cursor is in the block, so its language can be changed.
- A Copy button in the corner, as in Read mode (PRD NAV-8).
- Mermaid diagrams and math still show their source on a click.

## Sign the releases through SignPath Foundation

Added 2026-12-18. Unsigned releases make Windows warn before the installer runs, and Smart App Control blocks it
outright (`README.md`, Install). [SignPath Foundation](https://signpath.org/) signs open-source projects for free.

1. Have Markpad's public presence in place first: the website at <https://mattonweb.github.io/Markpad/> (section
   12.32 of `docs/SDD.md`), and a Wikipedia article if Matt goes ahead with one. Wikipedia asks people not to write
   about their own projects and deletes software articles without coverage in independent sources, so any draft goes
   through its Articles for Creation review with the connection disclosed.
2. Read SignPath's conditions and apply at <https://signpath.org/apply>.
3. Once accepted, sign `Markpad.exe` and the installer in `.github/workflows/release.yml`, with Velopack's signing
   options, and keep the release made only by GitHub Actions.
4. Take the warnings out of `README.md` and `site/download/`, and record the change in `docs/SDD.md` and
   `docs/CHECKLIST.md`.
