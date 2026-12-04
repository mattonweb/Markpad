namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// The name of one front matter property, such as <c>title</c> or <c>tags</c>.
/// </summary>
public readonly record struct PropertyName
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PropertyName"/> class.
    /// </summary>
    /// <param name="value">The property's name.</param>
    public PropertyName(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the property's name.
    /// </summary>
    public string Value { get; }
}
