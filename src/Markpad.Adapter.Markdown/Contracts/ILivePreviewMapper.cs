namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Maps Markdown text to what Live Preview draws over it, with the same parser and the same HTML as
/// <see cref="IMarkdownRenderer"/>, so Live Preview and Read mode agree (PRD LIVE-6).
/// </summary>
public interface ILivePreviewMapper
{
    /// <summary>
    /// Maps one version of a document's text near the view. Safe to call from several threads at once.
    /// </summary>
    /// <param name="source">The document's text, with every line ending as a line feed.</param>
    /// <param name="location">
    /// Where the document is on disk, which relative links and images resolve against; <see langword="null"/> for a
    /// document not yet saved.
    /// </param>
    /// <param name="visibleRange">The part of the text in view; the map also covers two screens either side.</param>
    /// <param name="options">What the caller decides about images, as for a render.</param>
    /// <returns>
    /// The map. When the text cannot be parsed, <see cref="LivePreviewMap.Outcome"/> says why and the map is empty.
    /// </returns>
    LivePreviewMap Map(
        MarkdownSource source,
        DocumentLocation? location,
        SourceRange visibleRange,
        RenderOptions options);
}
