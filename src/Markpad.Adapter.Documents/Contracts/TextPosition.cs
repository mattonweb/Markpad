namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// A position in session text, counted in UTF-16 code units from the start, with a line break as one unit: the same
/// count CodeMirror and Markdig use.
/// </summary>
public readonly record struct TextPosition
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TextPosition"/> class.
    /// </summary>
    /// <param name="value">The number of UTF-16 code units before the position.</param>
    public TextPosition(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the number of UTF-16 code units before the position.
    /// </summary>
    public int Value { get; }
}
