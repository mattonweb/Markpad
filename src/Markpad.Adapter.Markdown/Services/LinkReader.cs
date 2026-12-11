namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO.Abstractions;
using System.Linq;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Reads the links of a sanitized body and resolves each distinct address, so the host knows what a click on it
/// should do (PRD NAV-3).
/// </summary>
internal sealed class LinkReader
{
    #region Private Fields

    /// <summary>
    /// The extensions of the files Markpad opens itself rather than handing to Windows.
    /// </summary>
    private static readonly string[] MarkdownExtensions = [".md", ".markdown"];

    /// <summary>
    /// The file system the linked files are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkReader"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the linked files are on.</param>
    public LinkReader(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Reads and resolves every distinct link address in a sanitized body.
    /// </summary>
    /// <param name="document">The sanitized body.</param>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <returns>Each distinct address, in document order.</returns>
    public DocumentLink[] Read(IHtmlDocument document, DocumentLocation? location)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.QuerySelectorAll("a[href]")
            .Select(static anchor => anchor.GetAttribute("href") ?? string.Empty)
            .Distinct(StringComparer.Ordinal)
            .Select(href => this.ReadLink(new LinkAddress(href), location))
            .ToArray();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether a file is Markdown, which Markpad opens itself.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> for a <c>.md</c> or <c>.markdown</c> file.</returns>
    private static bool IsMarkdown(FilePath path)
    {
        return MarkdownExtensions.Any(extension => path.Value.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Reads the heading an address names after its <c>#</c>, which the document it opens scrolls to.
    /// </summary>
    /// <param name="address">The address as the HTML carries it.</param>
    /// <returns>The percent-decoded anchor, or <see langword="null"/> when the address names none.</returns>
    private static HeadingAnchor? AnchorOf(LinkAddress address)
    {
        int hash = address.Value.IndexOf('#', StringComparison.Ordinal);
        if (hash < 0 || hash == address.Value.Length - 1)
        {
            return null;
        }

        return new HeadingAnchor(Uri.UnescapeDataString(address.Value.Substring(hash + 1)));
    }

    /// <summary>
    /// Resolves one link address.
    /// </summary>
    /// <param name="address">The address as the HTML carries it.</param>
    /// <param name="location">The document's location.</param>
    /// <returns>The resolved link.</returns>
    private DocumentLink ReadLink(LinkAddress address, DocumentLocation? location)
    {
        ResolvedAddress resolved = AddressResolver.Resolve(address.Value, location);
        return resolved.Kind switch
        {
            AddressKind.Fragment =>
                new DocumentLink { Address = address, Kind = LinkKind.Anchor },
            AddressKind.Web or AddressKind.Mail =>
                new DocumentLink { Address = address, Kind = LinkKind.Web, WebAddress = resolved.WebAddress },
            AddressKind.Local =>
                this.ReadLocalLink(address, resolved.Path!.Value),
            _ =>
                new DocumentLink { Address = address, Kind = LinkKind.Unresolved },
        };
    }

    /// <summary>
    /// Resolves a link to a local file by checking that the file exists.
    /// </summary>
    /// <param name="address">The address as the HTML carries it.</param>
    /// <param name="path">The resolved file.</param>
    /// <returns>A document or file link, or an unresolved one naming the missing file.</returns>
    private DocumentLink ReadLocalLink(LinkAddress address, FilePath path)
    {
        IFile files = this._fileSystem.File;
        if (!files.Exists(path.Value))
        {
            return new DocumentLink { Address = address, Kind = LinkKind.Unresolved, Path = path };
        }

        if (!IsMarkdown(path))
        {
            return new DocumentLink { Address = address, Kind = LinkKind.File, Path = path };
        }

        return new DocumentLink { Address = address, Kind = LinkKind.Document, Path = path, Anchor = AnchorOf(address) };
    }

    #endregion
}
