namespace Markpad.Adapter.Markdown.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Opens the images rendered documents reference, by token, for the page that shows them.
/// </summary>
public interface IImageReader
{
    /// <summary>
    /// Opens one image. Only a token from a document's latest or previous render opens, and only a file whose first
    /// bytes are a known image format, so nothing in a document can make Markpad hand the page any other file.
    /// </summary>
    /// <param name="token">The token from the image's address.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// The image, or <see langword="null"/> when the token is not current, the file cannot be read, or it is not an
    /// image.
    /// </returns>
    Task<ImageContent?> OpenAsync(ImageToken token, CancellationToken cancellationToken = default);
}
