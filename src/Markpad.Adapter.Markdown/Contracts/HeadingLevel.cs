namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A heading's level, from 1 for <c>#</c> to 6 for <c>######</c>.
/// </summary>
public readonly record struct HeadingLevel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HeadingLevel"/> class.
    /// </summary>
    /// <param name="value">The level, from 1 to 6.</param>
    public HeadingLevel(int value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 6);
        this.Value = value;
    }

    /// <summary>
    /// Gets the level, from 1 to 6.
    /// </summary>
    public int Value { get; }
}
