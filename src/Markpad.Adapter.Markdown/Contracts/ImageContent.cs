namespace Markpad.Adapter.Markdown.Contracts;

using System.IO;

/// <summary>
/// The bytes of one image, opened for the page. The caller owns <see cref="Content"/> and disposes it.
/// </summary>
public sealed record ImageContent
{
    /// <summary>
    /// Gets the content type, read from the file's first bytes rather than its extension.
    /// </summary>
    required public MediaType ContentType { get; init; }

    /// <summary>
    /// Gets the file's bytes, positioned at the start.
    /// </summary>
    required public Stream Content { get; init; }
}
