namespace Markpad.Adapter.Logging.Entities;

using System;

/// <summary>
/// The minute after an entry was written in full, and how many times it has repeated since.
/// </summary>
internal sealed record RepeatWindow
{
    /// <summary>
    /// Gets the entry that was written in full.
    /// </summary>
    required public LogEntry Entry { get; init; }

    /// <summary>
    /// Gets when it was written, which is when the window opened.
    /// </summary>
    required public DateTimeOffset Opened { get; init; }

    /// <summary>
    /// Gets how many times it has repeated since, none of them written.
    /// </summary>
    public int Repeats { get; init; }
}
