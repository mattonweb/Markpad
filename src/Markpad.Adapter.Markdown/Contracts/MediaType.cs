namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A content type such as <c>image/png</c>.
/// </summary>
public readonly record struct MediaType
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MediaType"/> class.
    /// </summary>
    /// <param name="value">The content type.</param>
    public MediaType(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the content type.
    /// </summary>
    public string Value { get; }
}
