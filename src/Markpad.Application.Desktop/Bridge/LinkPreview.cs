namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A preview of the note a link leads to: its rendered HTML, its name, and the heading or block the link points at.
/// </summary>
internal sealed record LinkPreview
{
    /// <summary>
    /// Gets the note's name, which the preview shows above the note.
    /// </summary>
    required public string Title { get; init; }

    /// <summary>
    /// Gets the anchor of the heading or block the link points at, which the preview scrolls to; or
    /// <see langword="null"/> for the note's top.
    /// </summary>
    public HeadingAnchor? Anchor { get; init; }

    /// <summary>
    /// Gets the note's sanitized HTML.
    /// </summary>
    required public HtmlFragment Body { get; init; }
}
