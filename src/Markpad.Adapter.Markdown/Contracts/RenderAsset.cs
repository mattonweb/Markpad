namespace Markpad.Adapter.Markdown.Contracts;

using System.IO;

/// <summary>
/// One file of the render package, opened for the page. The caller owns <see cref="Content"/> and disposes it.
/// </summary>
public sealed record RenderAsset
{
    /// <summary>
    /// Gets the content type, from the file's extension.
    /// </summary>
    required public MediaType ContentType { get; init; }

    /// <summary>
    /// Gets the file's bytes, positioned at the start.
    /// </summary>
    required public Stream Content { get; init; }
}
