namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// One block of Markdown written from pasted HTML.
/// </summary>
internal sealed record MarkdownBlock
{
    /// <summary>
    /// Gets the block's Markdown, its lines joined by line feeds.
    /// </summary>
    required public string Text { get; init; }

    /// <summary>
    /// Gets what the block is.
    /// </summary>
    required public MarkdownBlockKind Kind { get; init; }
}
