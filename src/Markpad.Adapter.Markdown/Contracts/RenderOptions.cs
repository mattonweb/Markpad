namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// What the caller decides about one render: whether remote images load, and where local images are served from.
/// </summary>
public sealed record RenderOptions
{
    /// <summary>
    /// Gets a value indicating whether images at <c>http</c> and <c>https</c> addresses keep their address. When
    /// <see langword="false"/>, each becomes a placeholder that says it was blocked.
    /// </summary>
    required public bool AllowRemoteImages { get; init; }

    /// <summary>
    /// Gets the absolute address, ending in <c>/</c>, that local images are served under. A found image's address
    /// becomes this address, its <see cref="ImageToken"/>, a <c>/</c> and its file name; the host answers requests
    /// for it through <see cref="IImageReader"/>. A remote image on this address's host is blocked, so a document
    /// cannot name a token itself.
    /// </summary>
    required public Uri ImageBaseAddress { get; init; }
}
