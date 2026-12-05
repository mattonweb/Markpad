namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Consecutive lines that end the same way.
/// </summary>
public readonly record struct LineEndingRun
{
    /// <summary>
    /// Gets how the lines end.
    /// </summary>
    required public LineEnding Ending { get; init; }

    /// <summary>
    /// Gets how many consecutive lines end that way; never zero.
    /// </summary>
    required public LineCount Count { get; init; }
}
