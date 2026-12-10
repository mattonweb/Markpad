namespace Markpad.Application.Desktop.Pages;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Answers the document page's requests: the page and its files from <c>https://app.markpad/</c>, the render package
/// from <c>https://app.markpad/render/</c>, and a rendered document's images from <c>https://resource.markpad/</c>.
/// Anything else gets no answer. It knows nothing about the WebView, so each platform's channel can use it
/// (docs/SDD.md section 4.5).
/// </summary>
internal sealed class PageResourceServer
{
    /// <summary>
    /// The policy the page is sent with: scripts only from the page's own origin, never inline (PRD GFM-9). Styles
    /// may be inline because KaTeX and Mermaid set them on what they draw. Images may come from any https address,
    /// which covers the image host and remote images (PRD GFM-11), and from the <c>markpad:</c> scheme the Linux
    /// route serves them from. Scripts may read the image host's images, which a rich-text copy embeds (PRD EXP-5).
    /// </summary>
    public const string ContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self'; "
        + "img-src 'self' https: markpad: data:; connect-src https://" + PageAddresses.ResourceHost
        + " markpad://resource; base-uri 'none'; form-action 'none'";

    /// <summary>
    /// The path under the app host that the render package is served from.
    /// </summary>
    private const string RenderFolder = "render/";

    /// <summary>
    /// Opens the page's own files.
    /// </summary>
    private readonly DocumentAssetReader _documentAssets;

    /// <summary>
    /// Opens the render package's files and the images rendered documents reference.
    /// </summary>
    private readonly RenderResources _renderResources;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PageResourceServer"/> class.
    /// </summary>
    /// <param name="documentAssets">Opens the page's own files.</param>
    /// <param name="renderResources">Opens the render package's files and rendered documents' images.</param>
    public PageResourceServer(DocumentAssetReader documentAssets, RenderResources renderResources)
    {
        ArgumentNullException.ThrowIfNull(documentAssets);
        ArgumentNullException.ThrowIfNull(renderResources);
        this._documentAssets = documentAssets;
        this._renderResources = renderResources;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Gives the headers a response is sent with.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <returns>The headers, one per line, as WebView2 takes them.</returns>
    public static string HeadersFor(PageResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        string contentType = "Content-Type: " + response.ContentType.Value;
        return response.Kind switch
        {
            PageResponseKind.Page =>
                contentType + "\r\nCache-Control: no-cache\r\nContent-Security-Policy: " + ContentSecurityPolicy,
            PageResponseKind.Image =>
                contentType + "\r\nCache-Control: max-age=31536000, immutable\r\nAccess-Control-Allow-Origin: "
                + PageAddresses.PageOrigin,
            _ =>
                contentType + "\r\nCache-Control: no-cache",
        };
    }

    /// <summary>
    /// Answers one request.
    /// </summary>
    /// <param name="address">The requested address.</param>
    /// <param name="cancellationToken">Cancels opening an image.</param>
    /// <returns>The response, or <see langword="null"/> when there is nothing at the address.</returns>
    public async Task<PageResponse?> RespondAsync(Uri address, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.Scheme != Uri.UriSchemeHttps || !address.IsDefaultPort)
        {
            return null;
        }

        return address.Host switch
        {
            PageAddresses.AppHost =>
                this.OpenAppFile(address.AbsolutePath.TrimStart('/')),
            PageAddresses.ResourceHost =>
                await this.OpenImageAsync(address.AbsolutePath, cancellationToken).ConfigureAwait(false),
            _ =>
                null,
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads an address's path as an asset path.
    /// </summary>
    /// <param name="path">The path, without its leading slash.</param>
    /// <returns>The asset path, or <see langword="null"/> when the path is not one.</returns>
    private static AssetPath? ToAssetPath(string path)
    {
        try
        {
            return new AssetPath(path);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads an address's first segment as an image token.
    /// </summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The token, or <see langword="null"/> when the segment is not one.</returns>
    private static ImageToken? ToImageToken(string segment)
    {
        try
        {
            return new ImageToken(segment);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Opens a file under the app host: the render package's under <c>render/</c>, the page's otherwise.
    /// </summary>
    /// <param name="path">The address's path, without its leading slash.</param>
    /// <returns>The response, or <see langword="null"/> when there is no such file.</returns>
    private PageResponse? OpenAppFile(string path)
    {
        if (path.StartsWith(RenderFolder, StringComparison.Ordinal))
        {
            AssetPath? renderAsset = ToAssetPath(path.Substring(RenderFolder.Length));
            return renderAsset is null ? null : this._renderResources.OpenAsset(renderAsset.Value);
        }

        AssetPath? asset = ToAssetPath(path);
        return asset is null ? null : this._documentAssets.Open(asset.Value);
    }

    /// <summary>
    /// Opens an image by the token its address starts with: <c>/&lt;token&gt;/&lt;file name&gt;</c>. The file name
    /// only makes the address readable; the token alone decides which file opens.
    /// </summary>
    /// <param name="path">The address's path.</param>
    /// <param name="cancellationToken">Cancels opening the image.</param>
    /// <returns>The response, or <see langword="null"/> when the token is malformed or not current.</returns>
    private async Task<PageResponse?> OpenImageAsync(string path, CancellationToken cancellationToken)
    {
        ImageToken? token = ToImageToken(path.TrimStart('/').Split('/')[0]);
        if (token is null)
        {
            return null;
        }

        return await this._renderResources.OpenImageAsync(token.Value, cancellationToken).ConfigureAwait(false);
    }

    #endregion Private Methods
}
