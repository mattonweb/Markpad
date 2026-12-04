namespace Markpad.Application.Desktop.Pages;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Turns what the Markdown adapter opens for the page, its render package's files and rendered documents' images,
/// into responses.
/// </summary>
internal sealed class RenderResources
{
    /// <summary>
    /// Opens the render package's files.
    /// </summary>
    private readonly IRenderAssetReader _assets;

    /// <summary>
    /// Opens rendered documents' images by token.
    /// </summary>
    private readonly IImageReader _images;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderResources"/> class.
    /// </summary>
    /// <param name="assets">Opens the render package's files.</param>
    /// <param name="images">Opens rendered documents' images by token.</param>
    public RenderResources(IRenderAssetReader assets, IImageReader images)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(images);
        this._assets = assets;
        this._images = images;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Opens one of the render package's files.
    /// </summary>
    /// <param name="path">The file's path inside the package.</param>
    /// <returns>The response, or <see langword="null"/> when the package has no such file.</returns>
    public PageResponse? OpenAsset(AssetPath path)
    {
        RenderAsset? asset = this._assets.Open(path);
        return asset is null
            ? null
            : new PageResponse
            {
                ContentType = asset.ContentType,
                Content = asset.Content,
                Kind = PageResponseKind.Asset,
            };
    }

    /// <summary>
    /// Opens a rendered document's image.
    /// </summary>
    /// <param name="token">The token from the image's address.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The response, or <see langword="null"/> when the adapter refuses the token or the file.</returns>
    public async Task<PageResponse?> OpenImageAsync(ImageToken token, CancellationToken cancellationToken)
    {
        ImageContent? image = await this._images.OpenAsync(token, cancellationToken).ConfigureAwait(false);
        return image is null
            ? null
            : new PageResponse
            {
                ContentType = image.ContentType,
                Content = image.Content,
                Kind = PageResponseKind.Image,
            };
    }

    #endregion Public Methods
}
