namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// A number of words, as the page counts them for the status bar (PRD EDIT-9).
/// </summary>
internal readonly record struct WordCount
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WordCount"/> class.
    /// </summary>
    /// <param name="value">The number of words.</param>
    public WordCount(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the number of words.
    /// </summary>
    public int Value { get; }
}
