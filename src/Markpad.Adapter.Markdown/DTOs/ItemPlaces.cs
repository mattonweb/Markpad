namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Where one item of a list property is written, as offsets into the front matter's text.
/// </summary>
internal sealed record ItemPlaces
{
    /// <summary>
    /// Gets the item, with its quotes, when it can be edited in place; <see langword="null"/> for a nested list or
    /// mapping, which only its source can show.
    /// </summary>
    public SourceRange? Value { get; init; }

    /// <summary>
    /// Gets the item's line, with its newline, in a list of dashed lines whose item is on one line, so removing the
    /// range removes the item; <see langword="null"/> otherwise.
    /// </summary>
    public SourceRange? Entry { get; init; }
}
