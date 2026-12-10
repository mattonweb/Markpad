namespace Markpad.Adapter.Logging.Services;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Markpad.Adapter.Logging.Entities;
using Microsoft.Extensions.Logging;

/// <summary>
/// Writes entries to the log files as they come, one at a time from any thread, so an entry is on disk before a crash
/// can lose it. Each is a line with its local time, level and class, then the exception's lines indented under it;
/// repeats are counted rather than written, the home folder is written as <c>~</c>, and an entry is cut at 8,000
/// characters. When the disk is full or the folder may not be written, logging stops for the rest of the run, and
/// Markpad carries on: the log never stops a save or the app.
/// </summary>
internal sealed class LogWriter
{
    /// <summary>
    /// The most characters one entry takes, its exception included; the rest is cut.
    /// </summary>
    public const int MostCharactersPerEntry = 8000;

    /// <summary>
    /// Keeps entries from more than one thread from interleaving.
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The files the entries go in.
    /// </summary>
    private readonly LogFiles _files;

    /// <summary>
    /// Counts repeated entries rather than write them.
    /// </summary>
    private readonly RepeatFilter _repeats;

    /// <summary>
    /// Writes the home folder as <c>~</c>.
    /// </summary>
    private readonly PathScrubber _scrubber;

    /// <summary>
    /// The clock, read in local time, which the user knows when a problem happened in.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Whether a write has failed, which stops logging for the rest of the run. The one field that changes.
    /// </summary>
    private bool _stopped;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LogWriter"/> class.
    /// </summary>
    /// <param name="files">The files the entries go in.</param>
    /// <param name="repeats">Counts repeated entries rather than write them.</param>
    /// <param name="scrubber">Writes the home folder as <c>~</c>.</param>
    /// <param name="time">The clock.</param>
    public LogWriter(LogFiles files, RepeatFilter repeats, PathScrubber scrubber, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(repeats);
        ArgumentNullException.ThrowIfNull(scrubber);
        ArgumentNullException.ThrowIfNull(time);
        this._files = files;
        this._repeats = repeats;
        this._scrubber = scrubber;
        this._time = time;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Writes an entry, after a line for each repeat count that has closed; or only counts it, when it repeats one
    /// written in the last minute.
    /// </summary>
    /// <param name="entry">The entry.</param>
    public void Write(LogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (this._gate)
        {
            DateTimeOffset now = this._time.GetLocalNow();
            RepeatDecision decision = this._repeats.Admit(entry, now);
            IEnumerable<string> lines = decision.Closed.Select(window => FormatRepeats(window, now));
            this.Append(decision.WritesEntry ? lines.Append(FormatEntry(entry, now)) : lines, now);
        }
    }

    /// <summary>
    /// Writes the repeats still being counted, as Markpad quits.
    /// </summary>
    public void Finish()
    {
        lock (this._gate)
        {
            DateTimeOffset now = this._time.GetLocalNow();
            this.Append(this._repeats.CloseAll().Select(window => FormatRepeats(window, now)), now);
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes an entry as text: its first line, then its exception's lines indented under it, cut at
    /// <see cref="MostCharactersPerEntry"/> characters.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="now">The local time it is written at.</param>
    /// <returns>The text, ending in a line break.</returns>
    private static string FormatEntry(LogEntry entry, DateTimeOffset now)
    {
        StringBuilder text = new StringBuilder(FirstLine(entry, now, entry.Message));
        if (entry.Exception is not null)
        {
            foreach (string line in entry.Exception.ToString().ReplaceLineEndings("\n").Split('\n'))
            {
                text.Append(Environment.NewLine).Append("    ").Append(line);
            }
        }

        string written = text.Length > MostCharactersPerEntry
            ? text.ToString(0, MostCharactersPerEntry) + Environment.NewLine + "    (the rest of this entry was cut)"
            : text.ToString();
        return written + Environment.NewLine;
    }

    /// <summary>
    /// Writes a closed repeat count as one line: the entry's first line, and how many times it repeated.
    /// </summary>
    /// <param name="window">The repeat count.</param>
    /// <param name="now">The local time it is written at.</param>
    /// <returns>The text, ending in a line break.</returns>
    private static string FormatRepeats(RepeatWindow window, DateTimeOffset now)
    {
        string opened = window.Opened.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        string message = window.Entry.Message.ReplaceLineEndings(" ");
        string repeats = window.Repeats.ToString(CultureInfo.InvariantCulture);
        return FirstLine(window.Entry, now, $"Repeated {repeats} more times in the minute after {opened}: {message}")
            + Environment.NewLine;
    }

    /// <summary>
    /// Writes an entry's first line: its local time, level and class, then a message.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="now">The local time it is written at.</param>
    /// <param name="message">The message.</param>
    /// <returns>The line, with no line break.</returns>
    private static string FirstLine(LogEntry entry, DateTimeOffset now, string message)
    {
        string time = now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture);
        return $"{time} [{LevelName(entry.Level)}] {entry.Category}: {message}";
    }

    /// <summary>
    /// Gets a level's three-letter name.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns>The name.</returns>
    private static string LevelName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Critical =>
                "CRT",
            LogLevel.Error =>
                "ERR",
            LogLevel.Warning =>
                "WRN",
            LogLevel.Information =>
                "INF",
            _ =>
                "DBG",
        };
    }

    /// <summary>
    /// Adds lines to the files, with the home folder hidden, unless logging has stopped; a failed write stops it.
    /// </summary>
    /// <param name="lines">The lines, each ending in a line break.</param>
    /// <param name="now">The local time they are written at.</param>
    private void Append(IEnumerable<string> lines, DateTimeOffset now)
    {
        string text = string.Concat(lines);
        if (this._stopped || text.Length == 0)
        {
            return;
        }

        try
        {
            this._files.Append(this._scrubber.Scrub(text), now);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or RegexMatchTimeoutException)
        {
            this._stopped = true;
        }
    }

    #endregion Private Methods
}
