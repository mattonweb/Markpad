namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// A number of lines.
/// </summary>
public readonly record struct LineCount
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LineCount"/> class.
    /// </summary>
    /// <param name="value">The number of lines.</param>
    public LineCount(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the number of lines.
    /// </summary>
    public int Value { get; }
}
