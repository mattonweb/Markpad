namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A front matter property, with where it is written when the page may edit it.
/// </summary>
internal sealed record PlacedProperty
{
    /// <summary>
    /// Gets the property.
    /// </summary>
    required public DocumentProperty Property { get; init; }

    /// <summary>
    /// Gets where it is written; <see langword="null"/> when it can only be shown, as a TOML table is.
    /// </summary>
    public PropertyPlaces? Places { get; init; }
}
