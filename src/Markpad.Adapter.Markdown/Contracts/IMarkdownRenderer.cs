namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Turns Markdown text into sanitized HTML, the way GitHub renders it, together with the document's outline, its front
/// matter properties, its links and its images.
/// </summary>
public interface IMarkdownRenderer
{
    /// <summary>
    /// Renders one version of a document's text. Safe to call from several threads at once.
    /// </summary>
    /// <param name="source">The document's text, with every line ending as a line feed.</param>
    /// <param name="location">
    /// Where the document is on disk, which relative links and images resolve against; <see langword="null"/> for a
    /// document not yet saved.
    /// </param>
    /// <param name="options">What the caller decides about this render.</param>
    /// <returns>
    /// The rendered document. When the text cannot be rendered, <see cref="RenderedDocument.Outcome"/> says why and
    /// everything else is empty.
    /// </returns>
    RenderedDocument Render(MarkdownSource source, DocumentLocation? location, RenderOptions options);
}
