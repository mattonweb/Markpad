namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Reads the JSON messages the page sends. The page shows document content, so a message is checked field by field
/// and anything malformed is dropped rather than trusted.
/// </summary>
internal static class PageMessageReader
{
    #region Public Methods

    /// <summary>
    /// Reads one message.
    /// </summary>
    /// <param name="body">The message's JSON, as the page sent it.</param>
    /// <returns>
    /// The message, or <see langword="null"/> when it is malformed or of a type the host does not take.
    /// </returns>
    public static PageMessage? Read(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return Parse(body, ReadMessage);
    }

    /// <summary>
    /// Reads the message the page sends when files are dropped on it, with the files' paths, which only WebView2 can
    /// give: files to link in the tab being edited (PRD IMG-11), or to open (PRD OPEN-5).
    /// </summary>
    /// <param name="body">The message's JSON, as the page sent it.</param>
    /// <param name="paths">The dropped files' paths, as WebView2 gave them beside the message.</param>
    /// <returns>
    /// The message, or <see langword="null"/> when it is malformed, of another type, or came with no files.
    /// </returns>
    public static PageMessage? ReadDropped(string body, IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(paths);
        return paths.Count == 0 ? null : Parse(body, message => ReadDrop(message, paths));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads what the page asks for the files dropped on it.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="paths">The dropped files' paths.</param>
    /// <returns>The message, or <see langword="null"/> when it is of another type.</returns>
    private static PageMessage? ReadDrop(JsonElement message, IReadOnlyList<string> paths)
    {
        DocumentPath[] files = [.. paths.Select(static path => new DocumentPath(path))];
        return ReadString(message, "type") switch
        {
            "filesDropped" =>
                new FilesDropped { Tab = ReadTab(message), Files = files },
            "openFiles" =>
                new FilesOpened { Files = files },
            _ =>
                null,
        };
    }

    /// <summary>
    /// Parses a message and reads it, dropping it when it is malformed.
    /// </summary>
    /// <typeparam name="T">The kind of message read.</typeparam>
    /// <param name="body">The message's JSON.</param>
    /// <param name="read">Reads the message from its root object; throws when a field is missing or of the wrong
    /// kind.</param>
    /// <returns>The message, or <see langword="null"/> when it is malformed or not taken.</returns>
    private static T? Parse<T>(string body, Func<JsonElement, T?> read)
        where T : class
    {
        try
        {
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return read(document.RootElement);
            }
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads a message from its parsed JSON. Each reader throws when a field is missing or of the wrong kind.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> for a type the host does not take.</returns>
    private static PageMessage? ReadMessage(JsonElement message)
    {
        return message.GetProperty("type").GetString() switch
        {
            "ready" =>
                new PageReady(),
            "linkActivated" =>
                new LinkActivated
                {
                    Tab = ReadTab(message),
                    Address = new LinkAddress(ReadString(message, "href")),
                    Preview = ReadPreview(message),
                },
            "previewLink" =>
                new LinkPreviewRequested
                {
                    Tab = ReadTab(message),
                    Address = new LinkAddress(ReadString(message, "href")),
                    Request = new PreviewRequest(message.GetProperty("request").GetInt32()),
                    Preview = ReadPreview(message),
                },
            "checkWord" =>
                new SpellingRequested
                {
                    Word = new SpelledWord(ReadString(message, "word")),
                    Request = new SpellingRequest(message.GetProperty("request").GetInt32()),
                },
            "checkWords" =>
                ReadWordsCheck(message),
            "addWord" =>
                new DictionaryAddRequested { Word = new SpelledWord(ReadString(message, "word")) },
            "visibleRange" =>
                new VisibleRange
                {
                    Tab = ReadTab(message),
                    From = new SourceOffset(message.GetProperty("from").GetInt32()),
                    To = new SourceOffset(message.GetProperty("to").GetInt32()),
                },
            "shortcut" =>
                ReadShortcut(message),
            "changes" =>
                ReadEdits(message),
            "flushed" =>
                ReadFlushed(message),
            "mapNow" =>
                new MapRequested { Tab = ReadTab(message) },
            "imageInserted" =>
                new ImageInserted
                {
                    Tab = ReadTab(message),
                    FileName = message.GetProperty("name").GetString(),
                    Content = message.GetProperty("data").GetBytesFromBase64(),
                },
            "pickImage" =>
                new ImagePickRequested { Tab = ReadTab(message) },
            "viewState" =>
                new ViewStateReported
                {
                    Tab = ReadTab(message),
                    Cursor = new TextPosition(message.GetProperty("cursor").GetInt32()),
                    ScrollTop = new TextPosition(message.GetProperty("scrollTop").GetInt32()),
                },
            "block" =>
                ReadBlock(message),
            "selection" =>
                ReadStatus(message),
            "paste" =>
                new HtmlPasted
                {
                    Tab = ReadTab(message),
                    Html = new PastedHtml(ReadString(message, "html")),
                    Text = ReadString(message, "text"),
                },
            "printReady" =>
                new PrintReady(),
            "richText" =>
                new RichTextCopied
                {
                    Html = ReadString(message, "html"),
                    Text = ReadString(message, "text"),
                    IsDocument = message.GetProperty("document").GetBoolean(),
                },
            "saveDiagram" =>
                ReadDiagram(message),
            "pageError" =>
                new PageErrorReported
                {
                    Name = ReadString(message, "name"),
                    Frames = message.GetProperty("frames").EnumerateArray()
                        .Select(static frame => frame.GetString() ?? string.Empty)
                        .ToArray(),
                    Doing = message.TryGetProperty("doing", out JsonElement doing) ? doing.GetString() : null,
                },
            _ =>
                null,
        };
    }

    /// <summary>
    /// Reads a batch of edits. A batch must move the version on by exactly one.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> when its versions do not follow.</returns>
    private static EditsSent? ReadEdits(JsonElement message)
    {
        int baseVersion = message.GetProperty("baseVersion").GetInt32();
        if (message.GetProperty("version").GetInt32() != baseVersion + 1)
        {
            return null;
        }

        ImmutableArray<TextChange> changes = message.GetProperty("changes").EnumerateArray()
            .Select(ReadChange)
            .ToImmutableArray();
        return new EditsSent
        {
            Tab = ReadTab(message),
            BaseVersion = new TextVersion(baseVersion),
            Changes = new ChangeSet { Changes = changes },
        };
    }

    /// <summary>
    /// Reads one change of a batch. A change that ends before it starts is malformed.
    /// </summary>
    /// <param name="change">The change's object.</param>
    /// <returns>The change.</returns>
    /// <exception cref="FormatException">The change ends before it starts.</exception>
    private static TextChange ReadChange(JsonElement change)
    {
        int from = change.GetProperty("from").GetInt32();
        int to = change.GetProperty("to").GetInt32();
        if (to < from)
        {
            throw new FormatException("A change ends before it starts.");
        }

        return new TextChange
        {
            From = new TextPosition(from),
            To = new TextPosition(to),
            Inserted = new SessionText(ReadString(change, "insert")),
        };
    }

    /// <summary>
    /// Reads the answer to a flush, with the tab's undo history when the host asked for it. A negative version means
    /// the page does not hold the tab.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message.</returns>
    private static Flushed ReadFlushed(JsonElement message)
    {
        int number = message.GetProperty("version").GetInt32();
        TextVersion? version = number < 0 ? null : new TextVersion(number);
        bool hasHistory = message.TryGetProperty("history", out JsonElement history)
            && history.ValueKind == JsonValueKind.Object;
        EditHistory? kept = version is not { } at || !hasHistory
            ? null
            : new EditHistory { Version = at, Json = history.GetRawText() };
        return new Flushed { Tab = ReadTab(message), Version = version, History = kept };
    }

    /// <summary>
    /// Reads the cursor's line and column and the word counts, with no selected count when nothing is selected.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message.</returns>
    private static StatusReported ReadStatus(JsonElement message)
    {
        JsonElement selected = message.GetProperty("selectedWords");
        return new StatusReported
        {
            Tab = ReadTab(message),
            Cursor = new CursorPlace(message.GetProperty("line").GetInt32(), message.GetProperty("column").GetInt32()),
            Words = new WordCount(message.GetProperty("words").GetInt32()),
            SelectedWords = selected.ValueKind == JsonValueKind.Null ? null : new WordCount(selected.GetInt32()),
        };
    }

    /// <summary>
    /// Reads the kind of line the cursor is on, a heading level from 1 to 6 or 0 for any other line, and the formats
    /// the cursor is in, by name. A name the host does not know is left out.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message.</returns>
    /// <exception cref="FormatException">The level is not 0 to 6.</exception>
    private static BlockReported ReadBlock(JsonElement message)
    {
        int heading = message.GetProperty("heading").GetInt32();
        if (heading is < 0 or > 6)
        {
            throw new FormatException("A heading level is 0 to 6.");
        }

        FormatCommand format = heading == 0 ? FormatCommand.Paragraph : FormatCommand.Heading1 + (heading - 1);
        ActiveFormats formats = message.GetProperty("formats").EnumerateArray()
            .Aggregate(ActiveFormats.None, static (all, name) => all | ActiveFormat(name.GetString()));
        return new BlockReported { Tab = ReadTab(message), Format = format, Formats = formats };
    }

    /// <summary>
    /// Reads one format the cursor is in, by the name of the command that makes it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The format, or none for a name the host does not know.</returns>
    private static ActiveFormats ActiveFormat(string? name)
    {
        return name switch
        {
            "bold" =>
                ActiveFormats.Bold,
            "italic" =>
                ActiveFormats.Italic,
            "code" =>
                ActiveFormats.Code,
            "bulletList" =>
                ActiveFormats.BulletList,
            "numberedList" =>
                ActiveFormats.NumberedList,
            "taskList" =>
                ActiveFormats.TaskList,
            "quote" =>
                ActiveFormats.Quote,
            _ =>
                ActiveFormats.None,
        };
    }

    /// <summary>
    /// Reads a shortcut message.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> for a command the host does not take.</returns>
    private static ShortcutPressed? ReadShortcut(JsonElement message)
    {
        return ReadString(message, "command") switch
        {
            "open" => new ShortcutPressed { Command = ShortcutCommand.Open },
            "save" => new ShortcutPressed { Command = ShortcutCommand.Save },
            "saveAs" => new ShortcutPressed { Command = ShortcutCommand.SaveAs },
            "newTab" => new ShortcutPressed { Command = ShortcutCommand.NewTab },
            "closeTab" => new ShortcutPressed { Command = ShortcutCommand.CloseTab },
            "nextTab" => new ShortcutPressed { Command = ShortcutCommand.NextTab },
            "previousTab" => new ShortcutPressed { Command = ShortcutCommand.PreviousTab },
            "toggleMode" => new ShortcutPressed { Command = ShortcutCommand.ToggleMode },
            "toggleSource" => new ShortcutPressed { Command = ShortcutCommand.ToggleSource },
            "settings" => new ShortcutPressed { Command = ShortcutCommand.Settings },
            "print" => new ShortcutPressed { Command = ShortcutCommand.Print },
            "zoomIn" => new ShortcutPressed { Command = ShortcutCommand.ZoomIn },
            "zoomOut" => new ShortcutPressed { Command = ShortcutCommand.ZoomOut },
            _ => null,
        };
    }

    /// <summary>
    /// Reads a diagram to save (PRD NAV-5).
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> for a file type the host does not save.</returns>
    private static DiagramSaveRequested? ReadDiagram(JsonElement message)
    {
        DiagramFormat? format = ReadString(message, "format") switch
        {
            "png" => DiagramFormat.Png,
            "svg" => DiagramFormat.Svg,
            _ => null,
        };
        return format is DiagramFormat known
            ? new DiagramSaveRequested
            {
                Tab = ReadTab(message),
                Format = known,
                Content = message.GetProperty("data").GetBytesFromBase64(),
            }
            : null;
    }

    /// <summary>
    /// Reads a message's tab.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The tab.</returns>
    /// <exception cref="FormatException">The identifier is not 32 hexadecimal digits.</exception>
    private static TabId ReadTab(JsonElement message)
    {
        return new TabId(Guid.ParseExact(ReadString(message, "tabId"), "N"));
    }

    /// <summary>
    /// Reads the preview a clicked link is in, a field the page leaves out for a link in the document.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The request the preview answered, or <see langword="null"/> for a link in the document.</returns>
    private static PreviewRequest? ReadPreview(JsonElement message)
    {
        return message.TryGetProperty("preview", out JsonElement preview)
            ? new PreviewRequest(preview.GetInt32())
            : null;
    }

    /// <summary>
    /// Reads a request to check the words in view, which holds at most <see cref="WordsCheckRequested.MostWords"/>.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The request.</returns>
    private static WordsCheckRequested ReadWordsCheck(JsonElement message)
    {
        JsonElement words = message.GetProperty("words");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(words.GetArrayLength(), WordsCheckRequested.MostWords);
        return new WordsCheckRequested
        {
            Words = [.. words.EnumerateArray().Select(word => new SpelledWord(word.GetString() ?? string.Empty))],
            Request = new SpellingRequest(message.GetProperty("request").GetInt32()),
        };
    }

    /// <summary>
    /// Reads a string field that must be present and not null.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The field's value.</returns>
    private static string ReadString(JsonElement message, string name)
    {
        string? value = message.GetProperty(name).GetString();
        ArgumentNullException.ThrowIfNull(value);
        return value;
    }

    #endregion Private Methods
}
