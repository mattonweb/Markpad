namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// A link's address exactly as the rendered HTML carries it in <c>href</c>, which is what the page reports when the
/// link is clicked.
/// </summary>
public readonly record struct LinkAddress
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LinkAddress"/> class.
    /// </summary>
    /// <param name="value">The address as the HTML carries it.</param>
    public LinkAddress(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the address as the HTML carries it.
    /// </summary>
    public string Value { get; }
}
