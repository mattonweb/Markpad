namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Turns Markdown text into sanitized HTML, the way GitHub renders it, together with the document's outline and its
/// front matter properties.
/// </summary>
public interface IMarkdownRenderer
{
    /// <summary>
    /// Renders one version of a document's text. Safe to call from several threads at once.
    /// </summary>
    /// <param name="source">The document's text, with every line ending as a line feed.</param>
    /// <returns>
    /// The rendered document. When the text cannot be rendered, <see cref="RenderedDocument.Outcome"/> says why and
    /// the body, outline and properties are empty.
    /// </returns>
    RenderedDocument Render(MarkdownSource source);
}
