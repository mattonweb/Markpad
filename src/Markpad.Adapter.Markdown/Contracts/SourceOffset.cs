namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A position in a document's text, counted in UTF-16 code units from the start, with a line break as one unit.
/// CodeMirror counts positions the same way, so the page can use it without translation.
/// </summary>
public readonly record struct SourceOffset
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SourceOffset"/> class.
    /// </summary>
    /// <param name="value">The offset, zero or more.</param>
    public SourceOffset(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the offset, zero or more.
    /// </summary>
    public int Value { get; }
}
