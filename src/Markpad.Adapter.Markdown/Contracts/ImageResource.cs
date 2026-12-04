namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// One image a rendered document references, and what became of it.
/// </summary>
public sealed record ImageResource
{
    /// <summary>
    /// Gets the address as the document wrote it.
    /// </summary>
    required public ImageReference Reference { get; init; }

    /// <summary>
    /// Gets what became of the reference.
    /// </summary>
    required public ImageStatus Status { get; init; }

    /// <summary>
    /// Gets the token the image is served under, for a <see cref="ImageStatus.Found"/> image only.
    /// </summary>
    public ImageToken? Token { get; init; }

    /// <summary>
    /// Gets the resolved file, for a <see cref="ImageStatus.Found"/> or a missing local image.
    /// </summary>
    public FilePath? Path { get; init; }

    /// <summary>
    /// Gets the remote address, for a <see cref="ImageStatus.Remote"/> image only.
    /// </summary>
    public Uri? RemoteAddress { get; init; }
}
