namespace Markpad.Orchestrator.Workspace.Services;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Entities;

/// <summary>
/// The rules that turn one document session into the next: loading, saving, restoring, and the external-change
/// table in docs/SDD.md section 5.5. Each takes a session and returns a new one, so they hold no state.
/// </summary>
internal static class SessionChanges
{
    #region Public Methods

    /// <summary>
    /// Creates the session of an empty untitled tab.
    /// </summary>
    /// <param name="id">The tab's identifier.</param>
    /// <param name="mode">The mode it starts in.</param>
    /// <param name="order">Its place in the tab strip.</param>
    /// <returns>The session.</returns>
    public static DocumentSession Untitled(TabId id, TabMode mode, int order)
    {
        return new DocumentSession
        {
            Id = id,
            Text = new DocumentText { Text = SessionText.Empty, LineEndings = LineEndings.None },
            Version = TextVersion.First,
            Encoding = CodePage.Utf8,
            ByteOrderMark = false,
            SavedEncoding = CodePage.Utf8,
            SavedByteOrderMark = false,
            Disk = DiskState.Current,
            ReadOnly = false,
            HadUnsavedText = false,
            Mode = mode,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Order = order,
            Selected = false,
        };
    }

    /// <summary>
    /// Gives a new untitled tab the format its file is saved with: its encoding, and the ending its first line break
    /// takes, which the lines after it copy (PRD EDIT-17).
    /// </summary>
    /// <param name="untitled">The new tab's session, with no text yet.</param>
    /// <param name="format">The format.</param>
    /// <returns>The session, with its format.</returns>
    public static DocumentSession Formatted(DocumentSession untitled, FormatChoice format)
    {
        ArgumentNullException.ThrowIfNull(untitled);
        ArgumentNullException.ThrowIfNull(format);
        LineEndings endings = new LineEndings([], format.LineEnding ?? LineEnding.CarriageReturnLineFeed);
        return untitled with
        {
            Text = new DocumentText { Text = SessionText.Empty, LineEndings = endings },
            Encoding = format.Encoding,
            ByteOrderMark = format.ByteOrderMark,
        };
    }

    /// <summary>
    /// Gives a new tab the file it opens, and the ending the file's first new line takes when it has no line breaks to
    /// copy (PRD EDIT-17).
    /// </summary>
    /// <param name="untitled">The new tab's session, with no text yet.</param>
    /// <param name="document">The file as read.</param>
    /// <param name="firstEnding">The ending.</param>
    /// <returns>The session, loaded.</returns>
    public static DocumentSession Opened(DocumentSession untitled, LoadedDocument document, LineEnding firstEnding)
    {
        ArgumentNullException.ThrowIfNull(untitled);
        return Load(untitled with { Text = null, FirstEnding = firstEnding }, document);
    }

    /// <summary>
    /// Creates the session of a tab restored from the store, not loaded until it is selected (PRD SESS-6).
    /// </summary>
    /// <param name="state">The tab's entry in the store.</param>
    /// <param name="order">Its place in the tab strip.</param>
    /// <param name="selected">Whether it is the selected tab.</param>
    /// <returns>The session.</returns>
    public static DocumentSession Restored(TabState state, int order, bool selected)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Untitled(state.Id, state.Mode, order) with
        {
            Path = state.Path,
            Text = null,
            Hash = state.Hash,
            DiskHash = state.Hash,
            ReadAs = state.ReadAs,
            FirstEnding = state.NextEnding ?? LineEnding.CarriageReturnLineFeed,
            HadUnsavedText = state.Unsaved,
            Cursor = state.Cursor,
            ScrollTop = state.ScrollTop,
            Selected = selected,
        };
    }

    /// <summary>
    /// Gives a session the file's text as read now: the new text, its format, and its hash as both last loaded and
    /// last seen on disk. A file with no line breaks keeps the ending the session's next new line was to take.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="document">The file as read.</param>
    /// <returns>The session, loaded.</returns>
    public static DocumentSession Load(DocumentSession session, LoadedDocument document)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(document);
        LineEndings endings = new LineEndings(document.Format.LineEndings.Runs, session.NextEnding);
        DocumentText text = new DocumentText { Text = document.Text, LineEndings = endings };
        return session with
        {
            Path = document.RealPath,
            Text = text,
            Baseline = text,
            Version = session.Version.Next(),
            Encoding = document.Format.Encoding,
            ByteOrderMark = document.Format.ByteOrderMark,
            SavedEncoding = document.Format.Encoding,
            SavedByteOrderMark = document.Format.ByteOrderMark,
            Hash = document.Hash,
            DiskHash = document.Hash,
            Disk = DiskState.Current,
            ReadOnly = document.ReadOnly,
            HadUnsavedText = false,
        };
    }

    /// <summary>
    /// Gives a session its file as read again, or the disk state that explains why it could not be.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="read">The read.</param>
    /// <returns>The session after reloading.</returns>
    public static DocumentSession Reloaded(DocumentSession session, ReadOutcome read)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(read);
        if (read.Document is LoadedDocument document)
        {
            return Load(session, document);
        }

        DiskChangeKind kind = read.Status == ReadStatus.TooLarge ? DiskChangeKind.TooLarge : DiskChangeKind.Deleted;
        return Decide(session, new DiskChange { Kind = kind, Path = session.Path!.Value }).Session;
    }

    /// <summary>
    /// Gives a session its file's text as read in the encoding the user chose, which later reads keep to
    /// (PRD EDIT-16).
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="document">The file as read in that encoding.</param>
    /// <returns>The session, loaded.</returns>
    public static DocumentSession Reopened(DocumentSession session, LoadedDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Load(session, document) with { ReadAs = document.Format.Encoding };
    }

    /// <summary>
    /// Records a save: the saved text becomes the text last saved, so typing during the save still counts as a
    /// change. A file the user reopened in an encoding is read from now on in the one it was saved in.
    /// </summary>
    /// <param name="session">The session as it is now.</param>
    /// <param name="saved">The text that was written.</param>
    /// <param name="format">The format it was written in.</param>
    /// <param name="outcome">The save's outcome, with the hash and real path.</param>
    /// <returns>The session, saved.</returns>
    public static DocumentSession Saved(
        DocumentSession session,
        DocumentText saved,
        TextFormat format,
        SaveOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(outcome);
        return session with
        {
            Path = outcome.RealPath,
            Baseline = saved,
            SavedEncoding = format.Encoding,
            SavedByteOrderMark = format.ByteOrderMark,
            ReadAs = session.ReadAs is null ? null : format.Encoding,
            Hash = outcome.Hash,
            DiskHash = outcome.Hash,
            Disk = DiskState.Current,
            ReadOnly = false,
        };
    }

    /// <summary>
    /// Gives a session the encoding and line endings its next save writes (PRD EDIT-10). Its text stays as it is, so
    /// its version does too, and an edit the page made against that version still applies. A document with no line
    /// breaks takes the line ending for its first.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="choice">The encoding, byte-order mark and line ending.</param>
    /// <returns>The session, with its new format; the same session when it has no text.</returns>
    public static DocumentSession Reformatted(DocumentSession session, FormatChoice choice)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(choice);
        if (session.Text is not DocumentText text)
        {
            return session;
        }

        LineCount breaks = text.LineEndings.Breaks;
        LineEndings endings = choice.LineEnding is LineEnding ending
            ? new LineEndings([new LineEndingRun { Ending = ending, Count = breaks }], ending)
            : text.LineEndings;
        return session with
        {
            Text = text with { LineEndings = endings },
            Encoding = choice.Encoding,
            ByteOrderMark = choice.ByteOrderMark,
        };
    }

    /// <summary>
    /// Loads a restored tab when it is first selected: its unsaved text from the store, compared with its file on
    /// disk through the external-change table (PRD SESS-5).
    /// </summary>
    /// <param name="session">The restored session.</param>
    /// <param name="unsaved">The tab's unsaved text, or <see langword="null"/> when it has none.</param>
    /// <param name="disk">The file as read now, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The session, loaded.</returns>
    public static DocumentSession Restore(DocumentSession session, UnsavedText? unsaved, ReadOutcome? disk)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.Text is not null)
        {
            return session;
        }

        DocumentSession onDisk = disk?.Document is LoadedDocument document
            ? Load(session, document)
            : session with { Version = session.Version.Next(), Disk = Unavailable(disk) };
        return unsaved is null ? WithEmptyTextIfNone(onDisk) : WithUnsaved(onDisk, unsaved, session.Hash);
    }

    /// <summary>
    /// Gives a session the text an edit produced, as the next version.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="text">The edited text and its line endings.</param>
    /// <returns>The session, edited.</returns>
    public static DocumentSession Edited(DocumentSession session, DocumentText text)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session with { Text = text, Version = session.Version.Next() };
    }

    /// <summary>
    /// Keeps a session's text after its file changed on disk: the bar's Keep Mine.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The session, with no bar.</returns>
    public static DocumentSession KeepMine(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Disk == DiskState.ChangedOnDisk ? session with { Disk = DiskState.Current } : session;
    }

    /// <summary>
    /// Records a tab's mode, cursor and first line in view.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="mode">The mode.</param>
    /// <param name="cursor">The cursor's position.</param>
    /// <param name="scrollTop">The position of the first line in view.</param>
    /// <returns>The session, with its view.</returns>
    public static DocumentSession Viewed(
        DocumentSession session,
        TabMode mode,
        TextPosition cursor,
        TextPosition scrollTop)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session with { Mode = mode, Cursor = cursor, ScrollTop = scrollTop };
    }

    /// <summary>
    /// Records a tab's place in the tab strip and whether it is selected.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="order">Its place.</param>
    /// <param name="selected">The selected tab.</param>
    /// <returns>The session, arranged.</returns>
    public static DocumentSession Arranged(DocumentSession session, int order, TabId? selected)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session with { Order = order, Selected = session.Id == selected };
    }

    /// <summary>
    /// Applies the external-change table to a change another program made to a tab's file.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="change">The change.</param>
    /// <returns>The decision.</returns>
    public static ExternalDecision Decide(DocumentSession session, DiskChange change)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(change);
        return change.Kind switch
        {
            DiskChangeKind.Deleted =>
                WithDisk(session, DiskState.Missing),
            DiskChangeKind.TooLarge =>
                WithDisk(session, DiskState.TooLargeToReload),
            _ =>
                DecideContent(session, change.Document),
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Decides what a change to a file's content means for its tab.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="document">The file as read after the change.</param>
    /// <returns>The decision.</returns>
    private static ExternalDecision DecideContent(DocumentSession session, LoadedDocument? document)
    {
        bool known = document is null || (document.Hash == session.DiskHash && session.Disk == DiskState.Current);
        if (session.Text is null || known)
        {
            return new ExternalDecision { Session = session };
        }

        if (document!.Hash == session.Hash)
        {
            return WithDisk(session with { DiskHash = document.Hash }, DiskState.Current);
        }

        return session.Modified
            ? WithDisk(session with { DiskHash = document.Hash }, DiskState.ChangedOnDisk)
            : new ExternalDecision { Session = Load(session, document), Notice = NoticeKind.Reloaded };
    }

    /// <summary>
    /// Sets a session's disk state, telling the window only when it changed.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="disk">The new disk state.</param>
    /// <returns>The decision.</returns>
    private static ExternalDecision WithDisk(DocumentSession session, DiskState disk)
    {
        return new ExternalDecision
        {
            Session = session with { Disk = disk },
            Notice = session.Disk == disk ? null : NoticeKind.DiskStateChanged,
        };
    }

    /// <summary>
    /// Gets the disk state of a file that could not be loaded.
    /// </summary>
    /// <param name="disk">The read, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The disk state.</returns>
    private static DiskState Unavailable(ReadOutcome? disk)
    {
        return disk?.Status switch
        {
            null =>
                DiskState.Current,
            ReadStatus.TooLarge =>
                DiskState.TooLargeToReload,
            _ =>
                DiskState.Missing,
        };
    }

    /// <summary>
    /// Gives a session that has no text an empty one, as a restored tab whose file has gone has nothing else to show.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The session, with text.</returns>
    private static DocumentSession WithEmptyTextIfNone(DocumentSession session)
    {
        LineEndings none = new LineEndings([], session.NextEnding);
        return session.Text is null
            ? session with { Text = new DocumentText { Text = SessionText.Empty, LineEndings = none } }
            : session;
    }

    /// <summary>
    /// Puts a tab's unsaved text over its file's: the file's text stays the baseline, and a file that changed since
    /// the tab's last save shows the bar.
    /// </summary>
    /// <param name="session">The session with the file loaded, if it could be.</param>
    /// <param name="unsaved">The unsaved text.</param>
    /// <param name="storedHash">The hash the store kept for the file as last loaded or saved.</param>
    /// <returns>The session, loaded.</returns>
    private static DocumentSession WithUnsaved(DocumentSession session, UnsavedText unsaved, ContentHash? storedHash)
    {
        bool changed = session.Disk == DiskState.Current && session.Hash is not null && session.Hash != storedHash;
        return session with
        {
            Text = new DocumentText { Text = unsaved.Text, LineEndings = unsaved.Format.LineEndings },
            Encoding = unsaved.Format.Encoding,
            ByteOrderMark = unsaved.Format.ByteOrderMark,
            Disk = changed ? DiskState.ChangedOnDisk : session.Disk,
        };
    }

    #endregion
}
