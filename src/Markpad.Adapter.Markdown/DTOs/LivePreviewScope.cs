namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// What every step of one Live Preview map works from: the text, the part of it to map, and how widgets render.
/// The writer is the map's own, so a scope belongs to one map on one thread.
/// </summary>
internal sealed record LivePreviewScope
{
    /// <summary>
    /// Gets the document's text.
    /// </summary>
    required public MarkdownSource Source { get; init; }

    /// <summary>
    /// Gets the part of the text to map. A block that overlaps it is mapped whole.
    /// </summary>
    required public SourceRange Covered { get; init; }

    /// <summary>
    /// Gets where the document is, or <see langword="null"/> for a document not yet saved.
    /// </summary>
    required public DocumentLocation? Location { get; init; }

    /// <summary>
    /// Gets where the map's wikilinks and embeds resolve from.
    /// </summary>
    required public LinkScope Links { get; init; }

    /// <summary>
    /// Gets the caller's render options, for the images in widgets.
    /// </summary>
    required public RenderOptions Options { get; init; }

    /// <summary>
    /// Gets the writer for this map's widget HTML and link addresses.
    /// </summary>
    required public LivePreviewWriter Writer { get; init; }
}
