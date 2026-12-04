namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// Identifies a tab in the messages between the host and the page (docs/SDD.md section 4.6).
/// </summary>
internal readonly record struct TabId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TabId"/> class.
    /// </summary>
    /// <param name="value">The identifier, from 1.</param>
    public TabId(int value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
        this.Value = value;
    }

    /// <summary>
    /// Gets the identifier.
    /// </summary>
    public int Value { get; }
}
