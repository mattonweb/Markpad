namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// An image address as the document wrote it, before resolving. Empty when an image names no address.
/// </summary>
public readonly record struct ImageReference
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ImageReference"/> class.
    /// </summary>
    /// <param name="value">The address as written.</param>
    public ImageReference(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the address as written.
    /// </summary>
    public string Value { get; }
}
