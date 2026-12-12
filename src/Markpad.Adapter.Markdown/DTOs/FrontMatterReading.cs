namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Front matter read as properties, with where each is written and where a new one goes.
/// </summary>
internal sealed record FrontMatterReading
{
    /// <summary>
    /// Gets the top-level properties, in document order.
    /// </summary>
    required public PlacedProperty[] Properties { get; init; }

    /// <summary>
    /// Gets where a new property's line goes: the start of a line, as an offset into the front matter's text. It may
    /// be the text's length plus one, the start of the closing fence's line; <see langword="null"/> when no line can
    /// go there, as in a YAML mapping written in braces.
    /// </summary>
    required public SourceOffset? InsertAt { get; init; }
}
