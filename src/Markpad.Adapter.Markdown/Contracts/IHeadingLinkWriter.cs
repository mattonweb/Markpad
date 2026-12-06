namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Writes a link to one of a document's headings, for the outline's Copy link to heading (PRD NAV-7).
/// </summary>
public interface IHeadingLinkWriter
{
    /// <summary>
    /// Writes a link to a heading in the document's own link style: a wikilink, <c>[[Note#Heading]]</c>, when the
    /// document is in an Obsidian vault, and otherwise a Markdown link, <c>[Heading](note.md#heading)</c>, to the
    /// anchor Markdig gives the heading. Either names the document's file alone, so it works from a document in the
    /// same folder, or anywhere in the vault; a document never saved gets a link to the anchor alone.
    /// </summary>
    /// <param name="document">The document, or <see langword="null"/> before its first save.</param>
    /// <param name="heading">The heading.</param>
    /// <returns>
    /// The link, or <see langword="null"/> when a Markdown link is wanted and the heading has no anchor.
    /// </returns>
    string? Write(DocumentLocation? document, OutlineHeading heading);
}
