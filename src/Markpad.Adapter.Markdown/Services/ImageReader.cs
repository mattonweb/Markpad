namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Opens the image files the latest renders issued tokens for, after checking that each is an image.
/// </summary>
internal sealed class ImageReader : IImageReader
{
    #region Private Fields

    /// <summary>
    /// The file system the images are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// The tokens the latest renders issued.
    /// </summary>
    private readonly ImageCatalog _catalog;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageReader"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the images are on.</param>
    /// <param name="catalog">The tokens the latest renders issued.</param>
    public ImageReader(IFileSystem fileSystem, ImageCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(catalog);
        this._fileSystem = fileSystem;
        this._catalog = catalog;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<ImageContent?> OpenAsync(ImageToken token, CancellationToken cancellationToken = default)
    {
        FilePath? path = this._catalog.Find(token);
        if (path is null)
        {
            return null;
        }

        Stream? stream = this.TryOpen(path.Value);
        if (stream is null)
        {
            return null;
        }

        MediaType? type = await RecognizeAsync(stream, cancellationToken).ConfigureAwait(false);
        if (type is null)
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            return null;
        }

        return new ImageContent { ContentType = type.Value, Content = stream };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Reads a file's first bytes, recognizes its format, and rewinds it. Disposes the stream when reading fails.
    /// </summary>
    /// <param name="stream">The open file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The content type, or <see langword="null"/> when the file is not a known image format.</returns>
    private static async Task<MediaType?> RecognizeAsync(Stream stream, CancellationToken cancellationToken)
    {
        byte[] head = new byte[ImageSignature.Length];
        try
        {
            int count = await stream
                .ReadAtLeastAsync(head, head.Length, false, cancellationToken)
                .ConfigureAwait(false);
            stream.Position = 0;
            return ImageSignature.Detect(head.AsSpan(0, count));
        }
        catch (IOException)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Opens a file for reading, letting other programs keep writing, renaming or deleting it.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The open file, or <see langword="null"/> when it cannot be opened.</returns>
    private Stream? TryOpen(FilePath path)
    {
        IFile files = this._fileSystem.File;
        try
        {
            return files.Open(path.Value, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    #endregion
}
