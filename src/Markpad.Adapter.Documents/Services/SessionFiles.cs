namespace Markpad.Adapter.Documents.Services;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Entities;

/// <summary>
/// Converts between the session store's contracts and the files it writes. Reading a file back into contracts
/// throws <see cref="FormatException"/> or <see cref="ArgumentException"/> when a value in it is not valid.
/// </summary>
internal static class SessionFiles
{
    /// <summary>
    /// How the store's files are serialized: camel-case names and enum values, so the files read naturally.
    /// </summary>
    public static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    #region Public Methods

    /// <summary>
    /// Converts the tab list to the file written for it.
    /// </summary>
    /// <param name="session">The tabs.</param>
    /// <returns>The file.</returns>
    public static SessionFile ToSessionFile(SessionState session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new SessionFile
        {
            Format = SessionFile.CurrentFormat,
            Tabs = session.Tabs.Select(ToEntry).ToImmutableArray(),
            Selected = session.Selected?.ToString(),
        };
    }

    /// <summary>
    /// Converts a session file back to the tab list.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The tabs, or <see cref="SessionState.Empty"/> when the file is in another format.</returns>
    public static SessionState ToState(SessionFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Format != SessionFile.CurrentFormat)
        {
            return SessionState.Empty;
        }

        TabId? selected = file.Selected is null ? null : new TabId(Guid.ParseExact(file.Selected, "N"));
        return new SessionState { Tabs = file.Tabs.Select(ToTab).ToImmutableArray(), Selected = selected };
    }

    /// <summary>
    /// Converts a tab's unsaved text to the file written for it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The file.</returns>
    public static TextFile ToTextFile(UnsavedText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new TextFile
        {
            Format = SessionFile.CurrentFormat,
            Text = text.Text.Value,
            CodePage = text.Format.Encoding.Value,
            ByteOrderMark = text.Format.ByteOrderMark,
            LineEndings = text.Format.LineEndings.Runs
                .Select(static run => new EndingEntry { Ending = run.Ending, Count = run.Count.Value })
                .ToImmutableArray(),
            NextEnding = text.Format.LineEndings.Next,
        };
    }

    /// <summary>
    /// Converts a text file back to a tab's unsaved text.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The text, or <see langword="null"/> when the file is in another format.</returns>
    public static UnsavedText? ToText(TextFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Format != SessionFile.CurrentFormat)
        {
            return null;
        }

        IEnumerable<LineEndingRun> runs = file.LineEndings.Select(static entry => new LineEndingRun
        {
            Ending = entry.Ending,
            Count = new LineCount(entry.Count),
        });
        LineEndings endings = new LineEndings(runs, file.NextEnding ?? LineEnding.CarriageReturnLineFeed);
        return new UnsavedText
        {
            Text = new SessionText(file.Text),
            Format = new TextFormat
            {
                Encoding = new CodePage(file.CodePage),
                ByteOrderMark = file.ByteOrderMark,
                LineEndings = endings,
            },
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Converts a tab to its entry in the session file.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The entry.</returns>
    private static TabEntry ToEntry(TabState tab)
    {
        return new TabEntry
        {
            Id = tab.Id.ToString(),
            Path = tab.Path?.Value,
            Mode = tab.Mode,
            Cursor = tab.Cursor.Value,
            ScrollTop = tab.ScrollTop.Value,
            Hash = tab.Hash?.Value,
            ReadAs = tab.ReadAs?.Value,
            NextEnding = tab.NextEnding,
            Unsaved = tab.Unsaved,
        };
    }

    /// <summary>
    /// Converts an entry in the session file back to a tab.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The tab.</returns>
    private static TabState ToTab(TabEntry entry)
    {
        return new TabState
        {
            Id = new TabId(Guid.ParseExact(entry.Id, "N")),
            Path = entry.Path is null ? null : new DocumentPath(entry.Path),
            Mode = entry.Mode,
            Cursor = new TextPosition(entry.Cursor),
            ScrollTop = new TextPosition(entry.ScrollTop),
            Hash = entry.Hash is null ? null : new ContentHash(entry.Hash),
            ReadAs = entry.ReadAs is int readAs ? new CodePage(readAs) : null,
            NextEnding = entry.NextEnding,
            Unsaved = entry.Unsaved,
        };
    }

    #endregion
}
