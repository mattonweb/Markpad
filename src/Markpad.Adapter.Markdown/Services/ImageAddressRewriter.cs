namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Gives every image in a rendered body an address the page can load: a found local file gets its token address, a
/// remote image keeps its own, and anything else becomes a placeholder that says what failed (PRD IMG-1, IMG-4). In an
/// Obsidian vault, a bare file name that is not beside the document is looked for in the vault (PRD IMG-2).
/// </summary>
/// <remarks>
/// Runs on the parsed HTML before sanitizing, so Markdown images and images in raw HTML are handled alike, and a
/// drive path is rewritten before the sanitizer would remove it as an unknown scheme.
/// </remarks>
internal sealed class ImageAddressRewriter
{
    #region Private Fields

    /// <summary>
    /// The file system the images are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Finds an image by its bare name in the document's vault.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageAddressRewriter"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the images are on.</param>
    /// <param name="resolver">Finds an image by its bare name in the document's vault.</param>
    public ImageAddressRewriter(IFileSystem fileSystem, WikiLinkResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(resolver);
        this._fileSystem = fileSystem;
        this._resolver = resolver;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Rewrites every image in a parsed body.
    /// </summary>
    /// <param name="document">The parsed body, changed in place.</param>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>Every image, in document order, with what became of it.</returns>
    public ImageResource[] Rewrite(IHtmlDocument document, DocumentLocation? location, RenderOptions options)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);
        IElement[] images = document.QuerySelectorAll("img").ToArray();
        return images.Select(image => this.RewriteImage(image, location, options)).ToArray();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Works out an image file's token from its full path, last-write time and length.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The token.</returns>
    private static ImageToken TokenOf(IFileInfo file)
    {
        long ticks = file.LastWriteTimeUtc.Ticks;
        string identity = string.Join(
            '|',
            file.FullName,
            ticks.ToString(CultureInfo.InvariantCulture),
            file.Length.ToString(CultureInfo.InvariantCulture));
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
        return new ImageToken(Convert.ToHexStringLower(hash, 0, ImageToken.Length / 2));
    }

    /// <summary>
    /// Builds a found image's address: the base address, the token, and the file name.
    /// </summary>
    /// <param name="options">The render's options.</param>
    /// <param name="token">The image's token.</param>
    /// <param name="fileName">
    /// The file's name, which makes the address readable and gives the browser an extension.
    /// </param>
    /// <returns>The absolute address.</returns>
    private static string AddressOf(RenderOptions options, ImageToken token, string fileName)
    {
        Uri address = new Uri(options.ImageBaseAddress, token.Value + "/" + Uri.EscapeDataString(fileName));
        return address.AbsoluteUri;
    }

    /// <summary>
    /// Keeps a remote image, or blocks it when remote images are off or it names the image host.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="reference">The address as written.</param>
    /// <param name="address">The remote address.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the image.</returns>
    private static ImageResource KeepRemote(
        IElement image,
        ImageReference reference,
        Uri address,
        RenderOptions options)
    {
        Uri imageHost = options.ImageBaseAddress;
        bool namesImageHost = string.Equals(address.Host, imageHost.Host, StringComparison.OrdinalIgnoreCase);
        if (!options.AllowRemoteImages || namesImageHost)
        {
            return ReplaceWithPlaceholder(image, reference, ImageStatus.Blocked, null);
        }

        return new ImageResource { Reference = reference, Status = ImageStatus.Remote, RemoteAddress = address };
    }

    /// <summary>
    /// Replaces an image with a placeholder naming the address that failed.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="reference">The address as written.</param>
    /// <param name="status">Missing or blocked.</param>
    /// <param name="path">The resolved file, for a missing local image.</param>
    /// <returns>What became of the image.</returns>
    private static ImageResource ReplaceWithPlaceholder(
        IElement image,
        ImageReference reference,
        ImageStatus status,
        FilePath? path)
    {
        bool missing = status == ImageStatus.Missing;
        IDocument owner = image.Owner!;
        IElement placeholder = owner.CreateElement("span");
        placeholder.ClassName = missing ? "markdown-image-missing" : "markdown-image-blocked";
        string prefix = missing ? "Image not found: " : "Image blocked: ";
        placeholder.TextContent = prefix + Uri.UnescapeDataString(reference.Value);
        image.Replace(placeholder);
        return new ImageResource { Reference = reference, Status = status, Path = path };
    }

    /// <summary>
    /// Rewrites one image.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="location">The document's location.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the image.</returns>
    private ImageResource RewriteImage(IElement image, DocumentLocation? location, RenderOptions options)
    {
        ImageReference reference = new ImageReference(image.GetAttribute("src") ?? string.Empty);
        ResolvedAddress address = AddressResolver.Resolve(reference.Value, location);
        return address.Kind switch
        {
            AddressKind.Local =>
                this.RewriteLocal(image, reference, this.Locate(reference, address.Path!.Value, location), options),
            AddressKind.Web =>
                KeepRemote(image, reference, address.WebAddress!, options),
            AddressKind.Unresolvable =>
                ReplaceWithPlaceholder(image, reference, ImageStatus.Missing, null),
            _ =>
                ReplaceWithPlaceholder(image, reference, ImageStatus.Blocked, null),
        };
    }

    /// <summary>
    /// Finds a local image: where its address leads, or, when nothing is there and the address is a bare file name,
    /// the file of that name in the document's vault.
    /// </summary>
    /// <param name="reference">The address as written.</param>
    /// <param name="path">Where the address leads.</param>
    /// <param name="location">The document's location, or <see langword="null"/>.</param>
    /// <returns>The file to show, which may not exist.</returns>
    private FilePath Locate(ImageReference reference, FilePath path, DocumentLocation? location)
    {
        if (location is not { } document || this._fileSystem.File.Exists(path.Value))
        {
            return path;
        }

        return this._resolver.FindInVault(Uri.UnescapeDataString(reference.Value), document) ?? path;
    }

    /// <summary>
    /// Points a local image at its token address, or replaces it with a placeholder when the file does not exist.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="reference">The address as written.</param>
    /// <param name="path">The resolved file.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the image.</returns>
    private ImageResource RewriteLocal(IElement image, ImageReference reference, FilePath path, RenderOptions options)
    {
        IFileInfoFactory files = this._fileSystem.FileInfo;
        IFileInfo file = files.New(path.Value);
        if (!file.Exists)
        {
            return ReplaceWithPlaceholder(image, reference, ImageStatus.Missing, path);
        }

        ImageToken token = TokenOf(file);
        image.SetAttribute("src", AddressOf(options, token, file.Name));
        image.SetAttribute("loading", "lazy");
        return new ImageResource { Reference = reference, Status = ImageStatus.Found, Token = token, Path = path };
    }

    #endregion
}
