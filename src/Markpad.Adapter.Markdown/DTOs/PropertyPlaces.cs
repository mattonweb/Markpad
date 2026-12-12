namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Where a front matter property is written, so the page can edit it in place: offsets into the front matter's text,
/// from the first character after the opening fence's line.
/// </summary>
internal sealed record PropertyPlaces
{
    /// <summary>
    /// Gets the property's name, with its quotes when it has them.
    /// </summary>
    required public SourceRange Name { get; init; }

    /// <summary>
    /// Gets the property's whole lines, each with its newline, so removing the range removes the property cleanly. The
    /// last line's newline is the one before the closing fence.
    /// </summary>
    required public SourceRange Entry { get; init; }

    /// <summary>
    /// Gets the single value, with its quotes, when it can be edited in place; empty, after the colon, for a YAML
    /// property with no value. <see langword="null"/> for a list and for a value only its source can show, such as a
    /// nested mapping or a value on several lines.
    /// </summary>
    public SourceRange? Value { get; init; }

    /// <summary>
    /// Gets where a list and its items are written, for a list property.
    /// </summary>
    public ListPlaces? List { get; init; }
}
