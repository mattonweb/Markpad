namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// The document the window shows: where it came from, how it rendered, and the version the page has.
/// </summary>
internal sealed record ShownDocument
{
    /// <summary>
    /// Gets the file.
    /// </summary>
    required public DocumentLocation Location { get; init; }

    /// <summary>
    /// Gets the render, whose links decide what a click does.
    /// </summary>
    required public RenderedDocument Document { get; init; }

    /// <summary>
    /// Gets the version the page was sent.
    /// </summary>
    required public DocumentVersion Version { get; init; }
}
