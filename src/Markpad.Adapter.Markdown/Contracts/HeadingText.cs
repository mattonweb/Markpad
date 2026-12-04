namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A heading's text as a reader sees it, with the Markdown syntax removed.
/// </summary>
public readonly record struct HeadingText
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HeadingText"/> class.
    /// </summary>
    /// <param name="value">The plain text of the heading.</param>
    public HeadingText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the plain text of the heading.
    /// </summary>
    public string Value { get; }
}
