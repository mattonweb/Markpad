namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// One value of a front matter property. A list property has one value per item; a nested mapping or list is kept
/// as its YAML source text.
/// </summary>
public readonly record struct PropertyValue
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PropertyValue"/> class.
    /// </summary>
    /// <param name="value">The value as text.</param>
    public PropertyValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the value as text.
    /// </summary>
    public string Value { get; }
}
