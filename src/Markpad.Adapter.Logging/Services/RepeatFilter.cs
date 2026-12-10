namespace Markpad.Adapter.Logging.Services;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Logging.Entities;

/// <summary>
/// Keeps an error that fires in a loop from filling the log: an entry is written in full, and the same entry again
/// within a minute is only counted. When the minute is over, one line says how many times it repeated, and the next
/// repeat is written in full again. Two entries are the same when their class, level, message template and exception
/// type match, whatever the values in their placeholders. Not thread-safe: the writer calls it under its lock.
/// </summary>
internal sealed class RepeatFilter
{
    /// <summary>
    /// How long after an entry its repeats are counted rather than written.
    /// </summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The most windows open at once. Past it, a new entry is written with no window, so many different entries in
    /// one minute cannot grow the filter without end; the size limits on the files still hold.
    /// </summary>
    private const int MostWindows = 256;

    /// <summary>
    /// The open windows, by the key that says which entries are the same.
    /// </summary>
    private readonly Dictionary<string, RepeatWindow> _windows =
        new Dictionary<string, RepeatWindow>(StringComparer.Ordinal);

    #region Public Methods

    /// <summary>
    /// Decides what to write for an entry, and counts it when it is a repeat.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="now">The time it is written at.</param>
    /// <returns>The windows that closed with repeats in them, and whether the entry is written.</returns>
    public RepeatDecision Admit(LogEntry entry, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ImmutableArray<RepeatWindow> closed = this.Close(window => now - window.Opened >= RepeatFilter.Window);
        string key = KeyOf(entry);
        if (this._windows.TryGetValue(key, out RepeatWindow? open))
        {
            this._windows[key] = new RepeatWindow
            {
                Entry = open.Entry,
                Opened = open.Opened,
                Repeats = open.Repeats + 1,
            };
            return new RepeatDecision { Closed = closed, WritesEntry = false };
        }

        if (this._windows.Count < MostWindows)
        {
            this._windows[key] = new RepeatWindow { Entry = entry, Opened = now };
        }

        return new RepeatDecision { Closed = closed, WritesEntry = true };
    }

    /// <summary>
    /// Closes every window, as Markpad quits, so the repeats counted in the last minute are not lost.
    /// </summary>
    /// <returns>The windows that had repeats in them.</returns>
    public ImmutableArray<RepeatWindow> CloseAll()
    {
        return this.Close(static _ => true);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the key that says which entries are the same.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The key.</returns>
    private static string KeyOf(LogEntry entry)
    {
        string exception = entry.Exception?.GetType().FullName ?? string.Empty;
        return string.Join('\n', entry.Category, entry.Level, entry.Template, exception);
    }

    /// <summary>
    /// Removes the windows that match a condition.
    /// </summary>
    /// <param name="closes">Whether a window closes.</param>
    /// <returns>Those of them that had repeats in them, oldest first.</returns>
    private ImmutableArray<RepeatWindow> Close(Func<RepeatWindow, bool> closes)
    {
        KeyValuePair<string, RepeatWindow>[] closing = this._windows.Where(pair => closes(pair.Value)).ToArray();
        foreach (KeyValuePair<string, RepeatWindow> pair in closing)
        {
            this._windows.Remove(pair.Key);
        }

        return [.. closing.Select(static pair => pair.Value).Where(static window => window.Repeats > 0)
            .OrderBy(static window => window.Opened)];
    }

    #endregion Private Methods
}
