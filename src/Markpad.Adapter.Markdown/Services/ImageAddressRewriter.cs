namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Gives every image in a rendered body an address the page can load: a found local file gets its token address, a
/// remote image keeps its own, and anything else becomes a placeholder that says what failed (PRD IMG-1, IMG-4). In an
/// Obsidian vault, a bare file name that is not beside the document is looked for in the vault (PRD IMG-2). Each
/// address in the <c>srcset</c> of an image or of a <c>picture</c>'s <c>source</c> is handled the same way, but one
/// that is not found or is blocked is dropped from the list rather than shown as a placeholder: the image's own
/// <c>src</c> still shows.
/// </summary>
/// <remarks>
/// Runs on the parsed HTML before sanitizing, so Markdown images and images in raw HTML are handled alike, and a
/// drive path is rewritten before the sanitizer would remove it as an unknown scheme.
/// </remarks>
internal sealed class ImageAddressRewriter
{
    #region Private Fields

    /// <summary>
    /// The elements that hold image addresses: images, and the sources a <c>picture</c> chooses among.
    /// </summary>
    private const string ImageElements = "img, picture > source";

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
    /// <returns>Every image address, in document order, with what became of it.</returns>
    public ImageResource[] Rewrite(IHtmlDocument document, DocumentLocation? location, RenderOptions options)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);
        IElement[] elements = document.QuerySelectorAll(ImageElements).ToArray();
        return elements.SelectMany(element => this.RewriteElement(element, location, options)).ToArray();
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
    /// The file's name, which makes the address readable and gives the browser an extension. Escaped, so a comma in
    /// it cannot split a <c>srcset</c>.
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
    /// <param name="reference">The address as written.</param>
    /// <param name="address">The remote address.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the image.</returns>
    private static ImageResource ResolveRemote(ImageReference reference, Uri address, RenderOptions options)
    {
        Uri imageHost = options.ImageBaseAddress;
        bool namesImageHost = string.Equals(address.Host, imageHost.Host, StringComparison.OrdinalIgnoreCase);
        if (!options.AllowRemoteImages || namesImageHost)
        {
            return new ImageResource { Reference = reference, Status = ImageStatus.Blocked };
        }

        return new ImageResource { Reference = reference, Status = ImageStatus.Remote, RemoteAddress = address };
    }

    /// <summary>
    /// Replaces an image with a placeholder naming the address that failed.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="resource">The missing or blocked image.</param>
    /// <returns>The image, unchanged.</returns>
    private static ImageResource ReplaceWithPlaceholder(IElement image, ImageResource resource)
    {
        bool missing = resource.Status == ImageStatus.Missing;
        IDocument owner = image.Owner!;
        IElement placeholder = owner.CreateElement("span");
        placeholder.ClassName = missing ? "markdown-image-missing" : "markdown-image-blocked";
        string prefix = missing ? "Image not found: " : "Image blocked: ";
        placeholder.TextContent = prefix + Uri.UnescapeDataString(resource.Reference.Value);
        image.Replace(placeholder);
        return resource;
    }

    /// <summary>
    /// Writes one <c>srcset</c> candidate: its new address and the descriptor it was written with.
    /// </summary>
    /// <param name="address">The new address, or <see langword="null"/> for an image that cannot show.</param>
    /// <param name="descriptor">The width or density descriptor, such as <c>800w</c> or <c>2x</c>, if any.</param>
    /// <returns>The candidate, or <see langword="null"/> when it is dropped.</returns>
    private static string? WriteCandidate(string? address, string? descriptor)
    {
        if (address is null || string.IsNullOrEmpty(descriptor))
        {
            return address;
        }

        return address + " " + descriptor;
    }

    /// <summary>
    /// Writes a rewritten <c>srcset</c> back. When no candidate is left the attribute goes, and a <c>source</c>,
    /// which then offers nothing, goes with it.
    /// </summary>
    /// <param name="element">The image or source.</param>
    /// <param name="candidates">The candidates that can show.</param>
    private static void WriteSourceSet(IElement element, string[] candidates)
    {
        if (candidates.Length > 0)
        {
            element.SetAttribute("srcset", string.Join(", ", candidates));
            return;
        }

        element.RemoveAttribute("srcset");
        if (element is IHtmlSourceElement)
        {
            element.Remove();
        }
    }

    /// <summary>
    /// Rewrites one element's addresses: an image's <c>src</c>, then its <c>srcset</c> if the image still shows. An
    /// image with a <c>srcset</c> and no <c>src</c> keeps having none.
    /// </summary>
    /// <param name="element">The image or source.</param>
    /// <param name="location">The document's location.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of each address.</returns>
    private ImageResource[] RewriteElement(IElement element, DocumentLocation? location, RenderOptions options)
    {
        bool hasSourceSet = element.HasAttribute("srcset");
        bool rewritesSource = element is IHtmlImageElement && (element.HasAttribute("src") || !hasSourceSet);
        ImageResource[] source = rewritesSource ? [this.RewriteImage(element, location, options)] : [];
        ImageResource[] set = hasSourceSet && element.Parent is not null
            ? this.RewriteSourceSet(element, location, options)
            : [];
        return [.. source, .. set];
    }

    /// <summary>
    /// Rewrites an image's <c>src</c>.
    /// </summary>
    /// <param name="image">The image element.</param>
    /// <param name="location">The document's location.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the image.</returns>
    private ImageResource RewriteImage(IElement image, DocumentLocation? location, RenderOptions options)
    {
        ImageReference reference = new ImageReference(image.GetAttribute("src") ?? string.Empty);
        ImageResource resource = this.Resolve(reference, location, options);
        string? address = this.AddressFor(resource, options);
        if (address is null)
        {
            return ReplaceWithPlaceholder(image, resource);
        }

        image.SetAttribute("src", address);
        if (resource.Status == ImageStatus.Found)
        {
            image.SetAttribute("loading", "lazy");
        }

        return resource;
    }

    /// <summary>
    /// Rewrites each address in an element's <c>srcset</c>, dropping those that cannot show.
    /// </summary>
    /// <param name="element">The image or source.</param>
    /// <param name="location">The document's location.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of each address.</returns>
    private ImageResource[] RewriteSourceSet(IElement element, DocumentLocation? location, RenderOptions options)
    {
        SourceSet.ImageCandidate[] candidates = SourceSet.Parse(element.GetAttribute("srcset") ?? string.Empty)
            .ToArray();
        ImageResource[] resources = candidates
            .Select(candidate => this.Resolve(new ImageReference(candidate.Url ?? string.Empty), location, options))
            .ToArray();
        string[] kept = candidates
            .Zip(resources, (candidate, image) => WriteCandidate(this.AddressFor(image, options), candidate.Descriptor))
            .OfType<string>()
            .ToArray();
        WriteSourceSet(element, kept);
        return resources;
    }

    /// <summary>
    /// Works out what an address leads to, without changing the document.
    /// </summary>
    /// <param name="reference">The address as written.</param>
    /// <param name="location">The document's location.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>What became of the address.</returns>
    private ImageResource Resolve(ImageReference reference, DocumentLocation? location, RenderOptions options)
    {
        ResolvedAddress address = AddressResolver.Resolve(reference.Value, location);
        return address.Kind switch
        {
            AddressKind.Local =>
                this.ResolveLocal(reference, this.Locate(reference, address.Path!.Value, location)),
            AddressKind.Web =>
                ResolveRemote(reference, address.WebAddress!, options),
            AddressKind.Unresolvable =>
                new ImageResource { Reference = reference, Status = ImageStatus.Missing },
            _ =>
                new ImageResource { Reference = reference, Status = ImageStatus.Blocked },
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
    /// Gives a local image its token, or marks it missing when the file does not exist.
    /// </summary>
    /// <param name="reference">The address as written.</param>
    /// <param name="path">The resolved file.</param>
    /// <returns>What became of the image.</returns>
    private ImageResource ResolveLocal(ImageReference reference, FilePath path)
    {
        IFileInfoFactory files = this._fileSystem.FileInfo;
        IFileInfo file = files.New(path.Value);
        if (!file.Exists)
        {
            return new ImageResource { Reference = reference, Status = ImageStatus.Missing, Path = path };
        }

        ImageToken token = TokenOf(file);
        return new ImageResource { Reference = reference, Status = ImageStatus.Found, Token = token, Path = path };
    }

    /// <summary>
    /// Gives the address the page loads an image from: a found file's token address, or a remote image's own.
    /// </summary>
    /// <param name="resource">The image.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>The address, or <see langword="null"/> for an image that is missing or blocked.</returns>
    private string? AddressFor(ImageResource resource, RenderOptions options)
    {
        if (resource is { Status: ImageStatus.Found, Token: { } token, Path: { } path })
        {
            return AddressOf(options, token, this._fileSystem.Path.GetFileName(path.Value));
        }

        return resource.Status == ImageStatus.Remote ? resource.Reference.Value : null;
    }

    #endregion
}
