namespace Markpad.Orchestrator.Export.Entities;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The two Markdown adapter services an export reads through: the renderer and the image reader it fills.
/// </summary>
internal sealed record MarkdownReaders
{
    /// <summary>
    /// Gets the renderer.
    /// </summary>
    required public IMarkdownRenderer Renderer { get; init; }

    /// <summary>
    /// Gets the image reader, which opens the images the renderer's last render of a document found.
    /// </summary>
    required public IImageReader Images { get; init; }
}
