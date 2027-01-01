# Markpad

**A free Markdown editor for Windows.** Double-click a `.md` file and it opens formatted: headings, lists, tables,
checkboxes and pictures, ready to read or edit.

**[Download Markpad for Windows](https://github.com/mattonweb/Markpad/releases/latest/download/MarkpadApp-win-Setup.exe)**
· [Website](https://mattonweb.github.io/Markpad/) · [Other downloads](https://mattonweb.github.io/Markpad/download/)

![Markpad with a note called Spring planting: its properties as a table, then its heading and text, formatted.](site/images/live-preview.png)

## What it does

- **Edit as it looks.** Live Preview formats the text as you type and shows the Markdown only on the line you are
  editing. Source mode shows all of it, and Read mode shows the finished page.
- **Works with Obsidian notes.** Wikilinks, embeds, callouts, tags and properties work as they do in Obsidian.
- **Properties you can edit.** Front matter shows as a table of text, lists, dates, numbers and checkboxes, each
  edited in place.
- **Spelling checked**, with suggestions a right-click away. Code and links are left alone.
- **Math, diagrams and code**, drawn right in the document.
- **Print, PDF and HTML.** Export a web page that opens in any browser, even offline.
- **Never lose a word.** Your tabs and unsaved text come back after you quit, after a crash, or after Windows
  restarts.
- **Keeps itself up to date**, and sends nothing about you or your documents.

## Install

1. Download
   [MarkpadApp-win-Setup.exe](https://github.com/mattonweb/Markpad/releases/latest/download/MarkpadApp-win-Setup.exe).
2. Open it. Markpad installs for you only, with no administrator rights, adds itself to the Start menu and to Open
   with for Markdown files, and starts.

Markpad needs Windows 11. Its installer is not signed with a certificate yet, so Windows may warn you before it runs:

- Your browser may say the file is not commonly downloaded. Choose **Keep**.
- Windows may show **Windows protected your PC**. Choose **More info**, then **Run anyway**.
- If Smart App Control is turned on, Windows blocks the installer and offers no way past, and Markpad cannot be
  installed on that computer until its releases are signed.

Updates never show these warnings, because Markpad downloads them itself. To remove Markpad, uninstall it from
Settings › Apps › Installed apps; your tabs and settings stay.

There is also a [portable zip](https://github.com/mattonweb/Markpad/releases/latest/download/MarkpadApp-win-Portable.zip),
which installs nothing, and an [AppImage for Linux](https://github.com/mattonweb/Markpad/releases/latest/download/MarkpadApp.AppImage).
Make the AppImage executable with `chmod +x MarkpadApp.AppImage` and run it. It needs WebKitGTK 4.1, which most
desktops have; on Ubuntu and Debian the package is `libwebkit2gtk-4.1-0`. The Linux build is new and has been tried
only in a container, so reports are welcome. It has no Open with registration, each start opens its own window, and
files dropped on the page are not opened.

## Updates

Markpad looks for a newer version shortly after it starts and once a day, downloads it, and offers to restart into
it; if you carry on, it installs when you quit. Check for updates in the window menu looks straight away. Turn off
"Look for a new version" in Settings to stop the automatic checks. The check reads this repository's public releases
and sends nothing about you or your documents.

## Your unsaved text

Markpad keeps your open tabs, and any text you have not saved, in `%LOCALAPPDATA%\Markpad\Session\`, so they come
back after a quit, a crash or a Windows restart. That folder stays on your computer: Windows does not roam or sync it,
and Markpad never logs what is in it. Turn off "Keep tabs" in Settings, and quitting asks about unsaved tabs instead.
On Linux, tabs are kept in `~/.local/share/Markpad` and settings in `~/.config/Markpad`.

## Settings

Settings… in the window menu (Ctrl+,) covers the common ones. All of them live in
`%APPDATA%\Markpad\settings.json`, described by `settings.schema.json` beside `Markpad.exe`. A value Markpad cannot use
falls back to its default for that setting only, and Markpad says which. Make Markpad the default app… in the same
menu adds Markpad to Explorer's Open with list for `.md`, `.markdown`, `.mdown`, `.mkd`, `.txt` and `.log`, for your
user only, then opens Windows' Default apps, where you choose it. The installer adds it to Open with already; the
portable zip needs the menu command.

## Reporting a problem

Report a problem… in the window menu opens the folder that holds Markpad's log files and a new issue on GitHub, with
your version of Markpad and your system filled in. Markpad never sends its log anywhere: drag the newest
`markpad-….log` file into the issue if you choose to. Read it first. It names the files Markpad could not open or
save, with your home folder written as `~`, and never holds what your documents say.

The logs are in `%LOCALAPPDATA%\Markpad\Logs` on Windows and `~/.local/share/Markpad/Logs` on Linux, so you can find
them when Markpad will not start. They never take more than 2.5 MB: a file holds one day, up to 512 KB, and files
older than a week are deleted.

## Building Markpad yourself

See [CONTRIBUTING.md](CONTRIBUTING.md) for how Markpad is built, tested and released.

## License

MIT, see [LICENSE](LICENSE).
