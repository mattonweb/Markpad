namespace Markpad.Application.Desktop.Pages;

using System.IO;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The answer to one of the page's requests. The WebView reads <see cref="Content"/> after the handler returns.
/// </summary>
internal sealed record PageResponse
{
    /// <summary>
    /// Gets the content type.
    /// </summary>
    required public MediaType ContentType { get; init; }

    /// <summary>
    /// Gets the bytes, positioned at the start.
    /// </summary>
    required public Stream Content { get; init; }

    /// <summary>
    /// Gets what the response holds.
    /// </summary>
    required public PageResponseKind Kind { get; init; }
}
