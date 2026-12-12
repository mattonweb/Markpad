namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Where a list property's items are written, as offsets into the front matter's text.
/// </summary>
internal sealed record ListPlaces
{
    /// <summary>
    /// Gets how the list is written.
    /// </summary>
    required public ListStyle Style { get; init; }

    /// <summary>
    /// Gets each item's places, in order.
    /// </summary>
    required public ItemPlaces[] Items { get; init; }

    /// <summary>
    /// Gets a bracketed list's whole text, from <c>[</c> to <c>]</c>, which an edit writes again whole.
    /// <see langword="null"/> for a list of dashed lines.
    /// </summary>
    public SourceRange? Brackets { get; init; }

    /// <summary>
    /// Gets where a new item's line goes in a list of dashed lines: the start of the line after the last item.
    /// <see langword="null"/> for a bracketed list.
    /// </summary>
    public SourceOffset? InsertAt { get; init; }

    /// <summary>
    /// Gets what starts each item's line in a list of dashed lines, its indent and dash, such as <c>"  - "</c>; empty
    /// for a bracketed list.
    /// </summary>
    required public string ItemPrefix { get; init; }
}
