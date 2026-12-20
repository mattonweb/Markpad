namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Writes the messages the host sends the page, each as the script that delivers it: a call to
/// <c>window.markpad.receive</c>, which <c>document.js</c> defines. WebView 12.1.2 has no host-to-page message call,
/// so the host runs this script (docs/SDD.md section 4.6). The JSON writer escapes every character that could end the
/// call early, so document text cannot become script.
/// </summary>
internal static class HostMessageWriter
{
    #region Public Methods

    /// <summary>
    /// Writes the user's editor settings, for the page to apply to every tab.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Preferences(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Script(writer =>
        {
            writer.WriteString("type", "preferences");
            writer.WriteBoolean("lineNumbers", settings.LineNumbers);
            writer.WriteBoolean("wordWrap", settings.WordWrap);
            writer.WriteBoolean("spellCheck", settings.CheckSpelling && OperatingSystem.IsWindows());
            writer.WriteString("fontFamily", settings.EditorFontFamily.Value);
            writer.WriteNumber("fontSize", settings.EditorFontSize.Pixels);
        });
    }

    /// <summary>
    /// Writes the document's zoom level, for the page to draw every tab at.
    /// </summary>
    /// <param name="zoom">The level.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Zoom(ZoomLevel zoom)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "zoom");
            writer.WriteNumber("percent", zoom.Percent);
        });
    }

    /// <summary>
    /// Writes a tab's rendered HTML, for the page to show.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version this HTML was rendered from.</param>
    /// <param name="body">The sanitized HTML.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Rendered(TabId tab, DocumentVersion version, HtmlFragment body)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "rendered");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteNumber("version", version.Value);
            writer.WriteString("body", body.Value);
        });
    }

    /// <summary>
    /// Writes a tab's Live Preview map, for the page to draw over the text at <paramref name="version"/> and map
    /// forward through any edits made since (docs/SDD.md section 4.4). Each entry is a short array, since a map holds
    /// hundreds: <c>["s", from, to, kind, address?]</c> a style, <c>["h", from, to]</c> hidden syntax,
    /// <c>["m", from, to]</c> a bullet, <c>["t", from, to, 0|1]</c> a task's box, and
    /// <c>["w", from, to, html, 0|1]</c> an inline (0) or block (1) widget.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version of the text the map was made from.</param>
    /// <param name="map">The map.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string LivePreviewMap(TabId tab, TextVersion version, LivePreviewMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return Script(writer =>
        {
            writer.WriteString("type", "livePreviewMap");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteNumber("version", version.Value);
            writer.WriteNumber("from", map.Covered.From.Value);
            writer.WriteNumber("to", map.Covered.To.Value);
            writer.WriteStartArray("entries");
            foreach (LivePreviewEntry entry in map.Entries)
            {
                WriteEntry(writer, entry);
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes a YAML or TOML tab's syntax problems, found in a version of its text, for the editor to underline: each
    /// problem's start and end offsets and its message (PRD PLAIN-7).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version the problems were found in.</param>
    /// <param name="problems">The problems, which may be none.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Problems(TabId tab, TextVersion version, ImmutableArray<SyntaxProblem> problems)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "problems");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteNumber("version", version.Value);
            writer.WriteStartArray("problems");
            foreach (SyntaxProblem problem in problems)
            {
                writer.WriteStartObject();
                writer.WriteNumber("from", problem.Range.From.Value);
                writer.WriteNumber("to", problem.Range.To.Value);
                writer.WriteString("message", problem.Message.Value);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes a tab's headings, which the editor offers while a link to one of them is typed: each heading's text, for
    /// a wikilink, and the anchor Markdig gives it, for a Markdown link.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="headings">The whole document's headings.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Headings(TabId tab, OutlineHeading[] headings)
    {
        ArgumentNullException.ThrowIfNull(headings);
        return Script(writer =>
        {
            writer.WriteString("type", "headings");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteStartArray("headings");
            foreach (OutlineHeading heading in headings)
            {
                writer.WriteStartObject();
                writer.WriteString("text", heading.Text.Value);
                writer.WriteString("anchor", heading.Anchor.Value);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes the answer to a request for a link's preview: the note's name, its HTML and the anchor to scroll to,
    /// or an empty body when the link has no preview, so the page shows none.
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="preview">The preview, or <see langword="null"/> for none.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string LinkPreview(PreviewRequest request, LinkPreview? preview)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "linkPreview");
            writer.WriteNumber("request", request.Value);
            writer.WriteString("title", preview?.Title ?? string.Empty);
            writer.WriteString("anchor", preview?.Anchor?.Value ?? string.Empty);
            writer.WriteString("body", preview?.Body.Value ?? string.Empty);
        });
    }

    /// <summary>
    /// Writes the answer to a request for a word's spelling advice: whether it is misspelled, and the words suggested
    /// instead, best first (PRD EDIT-15).
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="advice">The advice.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Spelling(SpellingRequest request, SpellingAdvice advice)
    {
        ArgumentNullException.ThrowIfNull(advice);
        return Script(writer =>
        {
            writer.WriteString("type", "spelling");
            writer.WriteNumber("request", request.Value);
            writer.WriteBoolean("misspelled", advice.Misspelled);
            writer.WriteStartArray("suggestions");
            foreach (SpelledWord suggestion in advice.Suggestions)
            {
                writer.WriteStringValue(suggestion.Value);
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes the answer to a request to check the words in view: those that are misspelled, which the page underlines.
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="misspelled">The misspelled words.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string MisspelledWords(SpellingRequest request, ImmutableArray<SpelledWord> misspelled)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "misspelledWords");
            writer.WriteNumber("request", request.Value);
            writer.WriteStartArray("words");
            foreach (SpelledWord word in misspelled)
            {
                writer.WriteStringValue(word.Value);
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes Ctrl going down or up while the window's own controls have the keyboard, which the page does not see, so
    /// pressing it with the pointer still over a link in the editor shows the link's preview.
    /// </summary>
    /// <param name="down">Whether Ctrl went down.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Ctrl(bool down)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "ctrl");
            writer.WriteBoolean("down", down);
        });
    }

    /// <summary>
    /// Writes a request to scroll a tab to the block holding a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The source offset, such as an outline heading's.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Reveal(TabId tab, SourceOffset position)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "reveal");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteNumber("position", position.Value);
        });
    }

    /// <summary>
    /// Writes the script that hands the page a tab's whole text, for a tab it does not hold yet or one whose text the
    /// host replaced, with the undo history of a tab moved from another window.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <param name="history">The moved tab's undo history, or <see langword="null"/>.</param>
    /// <returns>The script.</returns>
    public static string Load(TabSnapshot tab, PageMode mode, EditHistory? history)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return Script(writer =>
        {
            writer.WriteString("type", "load");
            writer.WriteString("tabId", tab.Id.ToString());
            writer.WriteNumber("version", tab.Version.Value);
            writer.WriteString("mode", ModeName(mode));
            writer.WriteString("text", (tab.Text ?? SessionText.Empty).Value);
            writer.WriteNumber("cursor", tab.Cursor.Value);
            writer.WriteNumber("scrollTop", tab.ScrollTop.Value);
            HistoryMessageWriter.WriteHistory(writer, tab.Version, history);
        });
    }

    /// <summary>
    /// Writes the script that shows a tab the page holds, in a mode.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <returns>The script.</returns>
    public static string Select(TabId tab, PageMode mode)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "select");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteString("mode", ModeName(mode));
        });
    }

    /// <summary>
    /// Writes the script that gives the page the emoji shortcodes the editor suggests after a colon, each as its code
    /// and its emoji in a pair, which keeps the list short.
    /// </summary>
    /// <param name="shortcodes">The shortcodes.</param>
    /// <returns>The script.</returns>
    public static string Emoji(IReadOnlyList<EmojiShortcode> shortcodes)
    {
        ArgumentNullException.ThrowIfNull(shortcodes);
        return Script(writer =>
        {
            writer.WriteString("type", "emoji");
            writer.WriteStartArray("emoji");
            foreach (EmojiShortcode shortcode in shortcodes)
            {
                writer.WriteStartArray();
                writer.WriteStringValue(shortcode.Code);
                writer.WriteStringValue(shortcode.Emoji);
                writer.WriteEndArray();
            }

            writer.WriteEndArray();
        });
    }

    /// <summary>
    /// Writes the script that makes the page forget a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string Close(TabId tab)
    {
        return TabScript("close", tab);
    }

    /// <summary>
    /// Writes the script that asks the page to send a tab's edits now and answer <c>flushed</c>.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string Flush(TabId tab)
    {
        return TabScript("flush", tab);
    }

    /// <summary>
    /// Writes a message object and wraps it in the call that delivers it. <see cref="PrintMessageWriter"/> writes its
    /// messages with it too.
    /// </summary>
    /// <param name="writeMembers">Writes the object's members.</param>
    /// <returns>The script.</returns>
    public static string Script(Action<Utf8JsonWriter> writeMembers)
    {
        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writeMembers(writer);
            writer.WriteEndObject();
        }

        return "window.markpad.receive(" + Encoding.UTF8.GetString(buffer.WrittenSpan) + ");";
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a mode's name in the bridge.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <returns>The name.</returns>
    private static string ModeName(PageMode mode)
    {
        return mode switch
        {
            PageMode.Read => "read",
            PageMode.LivePreview => "livePreview",
            PageMode.PlainText => "plainText",
            PageMode.Yaml => "yaml",
            PageMode.Toml => "toml",
            _ => "source",
        };
    }

    /// <summary>
    /// Writes one Live Preview entry as its short array.
    /// </summary>
    /// <param name="writer">The writer, inside the entries array.</param>
    /// <param name="entry">The entry.</param>
    private static void WriteEntry(Utf8JsonWriter writer, LivePreviewEntry entry)
    {
        writer.WriteStartArray();
        writer.WriteStringValue(EntryCode(entry));
        writer.WriteNumberValue(entry.Range.From.Value);
        writer.WriteNumberValue(entry.Range.To.Value);
        switch (entry)
        {
            case LivePreviewStyle style:
                writer.WriteStringValue(StyleName(style));
                WriteAddress(writer, style.Address);
                break;
            case LivePreviewTask task:
                writer.WriteNumberValue(task.IsChecked ? 1 : 0);
                break;
            case LivePreviewWidget widget:
                writer.WriteStringValue(widget.Html.Value);
                writer.WriteNumberValue(widget.Placement == WidgetPlacement.Block ? 1 : 0);
                break;
        }

        writer.WriteEndArray();
    }

    /// <summary>
    /// Writes a link style's address, when it has one.
    /// </summary>
    /// <param name="writer">The writer, inside the entry's array.</param>
    /// <param name="address">The address, or <see langword="null"/>.</param>
    private static void WriteAddress(Utf8JsonWriter writer, LinkAddress? address)
    {
        if (address is LinkAddress link)
        {
            writer.WriteStringValue(link.Value);
        }
    }

    /// <summary>
    /// Gets the code that starts an entry's array.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The code.</returns>
    private static string EntryCode(LivePreviewEntry entry)
    {
        return entry switch
        {
            LivePreviewStyle => "s",
            LivePreviewBullet => "m",
            LivePreviewTask => "t",
            LivePreviewWidget => "w",
            _ => "h",
        };
    }

    /// <summary>
    /// Gets a style's name in the bridge, which the page's style sheet uses as a class name after <c>lp-</c>. A
    /// callout's name carries its kind, as <c>callout-tip</c>, which picks its colors.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <returns>The name.</returns>
    private static string StyleName(LivePreviewStyle style)
    {
        return style.Kind switch
        {
            LivePreviewStyleKind.Heading1 => "h1",
            LivePreviewStyleKind.Heading2 => "h2",
            LivePreviewStyleKind.Heading3 => "h3",
            LivePreviewStyleKind.Heading4 => "h4",
            LivePreviewStyleKind.Heading5 => "h5",
            LivePreviewStyleKind.Heading6 => "h6",
            LivePreviewStyleKind.Bold => "bold",
            LivePreviewStyleKind.Italic => "italic",
            LivePreviewStyleKind.Strikethrough => "strike",
            LivePreviewStyleKind.Highlight => "mark",
            LivePreviewStyleKind.InlineCode => "code",
            LivePreviewStyleKind.Link => "link",
            LivePreviewStyleKind.WikiLink => "wikilink",
            LivePreviewStyleKind.UnresolvedLink => "unresolved",
            LivePreviewStyleKind.Tag => "tag",
            LivePreviewStyleKind.ListNumber => "number",
            LivePreviewStyleKind.Quote => "quote",
            LivePreviewStyleKind.CalloutTitle => "callout-title",
            _ => "callout-" + (style.Callout ?? CalloutKind.Note).ToString().ToLowerInvariant(),
        };
    }

    /// <summary>
    /// Writes a script whose message has only a type and a tab.
    /// </summary>
    /// <param name="type">The message's type.</param>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    private static string TabScript(string type, TabId tab)
    {
        return Script(writer =>
        {
            writer.WriteString("type", type);
            writer.WriteString("tabId", tab.ToString());
        });
    }

    #endregion Private Methods
}
