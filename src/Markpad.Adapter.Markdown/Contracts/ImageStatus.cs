namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// What became of one image reference in a render.
/// </summary>
public enum ImageStatus
{
    /// <summary>
    /// A local file that exists. Its address in the HTML names its <see cref="ImageToken"/>.
    /// </summary>
    Found,

    /// <summary>
    /// An <c>http</c> or <c>https</c> image, kept at its own address.
    /// </summary>
    Remote,

    /// <summary>
    /// A local file that does not exist, or a relative address in a document that has no location yet. The HTML shows
    /// a placeholder naming the address.
    /// </summary>
    Missing,

    /// <summary>
    /// An address Markpad will not load: a scheme such as <c>data:</c> or <c>javascript:</c>, a network path, a
    /// remote image while remote images are off, or an address on the image host itself. The HTML shows a placeholder.
    /// </summary>
    Blocked,
}
