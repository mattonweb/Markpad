# Markpad

A Markdown viewer and editor for opening, editing and exporting `.md` files.

- `docs/PRD.md` and `docs/SDD.md` — the phase 1 requirements and design, with the milestones that build them.
- `src/Markpad.slnx` — the solution. Project names and pinned versions are in `CLAUDE.md`.
- `CLAUDE.md` — the working agreement for AI coding sessions in this repository.
- `src/.editorconfig` — the house C# style, a verbatim copy of the one in [Signalbox](https://github.com/mattonweb/Signalbox).

## Built with

- .NET 10 and C# 14.
- [Avalonia](https://avaloniaui.net/) 12 for the window, from milestone 2.
- [Markdig](https://github.com/xoofx/markdig) 1.6.0 to parse Markdown,
  [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) 11.0.75 to clean the HTML it writes, and
  [YamlDotNet](https://github.com/aaubry/YamlDotNet) 18.1.0 to read front matter.
- MSTest 4.5.3 for the tests.

Export is to HTML first (milestone 4), then printing and PDF (milestone 9), as `docs/PRD.md` section 6.10 says.

## Build and test

```powershell
dotnet test src/Markpad.slnx
```

## License

MIT, see `LICENSE`.
