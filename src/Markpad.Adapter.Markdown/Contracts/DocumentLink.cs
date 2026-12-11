namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// One distinct link address in a rendered document, resolved. The host finds the entry for the address the page
/// reports when a link is clicked, so only a link the document holds can be opened.
/// </summary>
public sealed record DocumentLink
{
    /// <summary>
    /// Gets the address as the rendered HTML carries it.
    /// </summary>
    required public LinkAddress Address { get; init; }

    /// <summary>
    /// Gets what the link leads to.
    /// </summary>
    required public LinkKind Kind { get; init; }

    /// <summary>
    /// Gets the resolved file, for a <see cref="LinkKind.Document"/> or <see cref="LinkKind.File"/> link, and for an
    /// unresolved one whose file is missing.
    /// </summary>
    public FilePath? Path { get; init; }

    /// <summary>
    /// Gets the address to open, for a <see cref="LinkKind.Web"/> link only.
    /// </summary>
    public Uri? WebAddress { get; init; }

    /// <summary>
    /// Gets the heading a <see cref="LinkKind.Document"/> link names after its <c>#</c>, percent-decoded, such as
    /// <c>sowing-dates</c> in <c>Seed%20list.md#sowing-dates</c>; <see langword="null"/> when it names none.
    /// </summary>
    public HeadingAnchor? Anchor { get; init; }
}
