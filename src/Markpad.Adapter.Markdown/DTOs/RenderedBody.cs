namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The sanitized body of one render, with the images and links read from it.
/// </summary>
internal sealed record RenderedBody
{
    /// <summary>
    /// Gets the sanitized HTML.
    /// </summary>
    required public HtmlFragment Html { get; init; }

    /// <summary>
    /// Gets every image the body references, in document order.
    /// </summary>
    required public ImageResource[] Images { get; init; }

    /// <summary>
    /// Gets each distinct link address in the body, in document order.
    /// </summary>
    required public DocumentLink[] Links { get; init; }
}
