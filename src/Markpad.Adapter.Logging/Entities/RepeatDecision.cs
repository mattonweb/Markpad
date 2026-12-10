namespace Markpad.Adapter.Logging.Entities;

using System.Collections.Immutable;

/// <summary>
/// What the log writes for one entry: a line for each window that has closed on repeats, then the entry itself
/// unless it repeats one written in the last minute.
/// </summary>
internal sealed record RepeatDecision
{
    /// <summary>
    /// Gets the windows that closed with repeats in them, each written as one line that says how many.
    /// </summary>
    required public ImmutableArray<RepeatWindow> Closed { get; init; }

    /// <summary>
    /// Gets a value indicating whether the entry is written; it is not when it only repeats one written in the last
    /// minute, and is counted instead.
    /// </summary>
    required public bool WritesEntry { get; init; }
}
