namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// The <c>id</c> GitHub gives a heading, so <c>[link](#some-heading)</c> reaches it. Empty when a heading has none.
/// </summary>
public readonly record struct HeadingAnchor
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HeadingAnchor"/> class.
    /// </summary>
    /// <param name="value">The identifier, without the leading <c>#</c>.</param>
    public HeadingAnchor(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the identifier, without the leading <c>#</c>.
    /// </summary>
    public string Value { get; }
}
