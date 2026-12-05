namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A stretch of a document's text, from one <see cref="SourceOffset"/> up to, but not including, another.
/// </summary>
public readonly record struct SourceRange
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SourceRange"/> class.
    /// </summary>
    /// <param name="from">Where the range starts.</param>
    /// <param name="to">Where the range ends, not included; never before <paramref name="from"/>.</param>
    public SourceRange(SourceOffset from, SourceOffset to)
    {
        if (to.Value < from.Value)
        {
            throw new ArgumentOutOfRangeException(nameof(to), to.Value, "A range cannot end before it starts.");
        }

        this.From = from;
        this.To = to;
    }

    /// <summary>
    /// Gets where the range starts.
    /// </summary>
    public SourceOffset From { get; }

    /// <summary>
    /// Gets where the range ends, not included.
    /// </summary>
    public SourceOffset To { get; }
}
