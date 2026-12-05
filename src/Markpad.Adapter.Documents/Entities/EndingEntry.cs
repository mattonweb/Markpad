namespace Markpad.Adapter.Documents.Entities;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A run of line breaks that end the same way, as a tab's text file writes it.
/// </summary>
internal sealed record EndingEntry
{
    /// <summary>
    /// Gets the ending.
    /// </summary>
    required public LineEnding Ending { get; init; }

    /// <summary>
    /// Gets how many breaks in a row end this way.
    /// </summary>
    required public int Count { get; init; }
}
