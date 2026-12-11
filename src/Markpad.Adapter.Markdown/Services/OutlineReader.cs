namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Linq;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Reads a document's headings from the syntax tree, for the outline panel, and the blocks an identifier names, which
/// a link can reach as it reaches a heading.
/// </summary>
internal static class OutlineReader
{
    #region Public Methods

    /// <summary>
    /// Reads every heading, in document order, including headings inside quotes, lists and alerts.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    /// <returns>The headings.</returns>
    public static OutlineHeading[] Read(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.Descendants<HeadingBlock>().Select(ToOutlineHeading).ToArray();
    }

    /// <summary>
    /// Reads every block an identifier names, <c>^id</c>, in document order: the identifier's parser gave each the
    /// <c>id</c> the rendered HTML carries.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    /// <returns>The blocks.</returns>
    public static AnchoredBlock[] ReadBlocks(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.Descendants<Block>().Select(ToAnchoredBlock).OfType<AnchoredBlock>().ToArray();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Turns a block an identifier names into its entry.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <returns>The entry, or <see langword="null"/> when no identifier names the block.</returns>
    private static AnchoredBlock? ToAnchoredBlock(Block block)
    {
        string? id = block.TryGetAttributes()?.Id;
        if (id is null || !id.StartsWith('^'))
        {
            return null;
        }

        return new AnchoredBlock { Anchor = new HeadingAnchor(id), Position = new SourceOffset(block.Span.Start) };
    }

    /// <summary>
    /// Turns one heading block into an outline entry. The anchor is the identifier Markdig's GitHub auto-identifiers
    /// gave the heading while parsing, the same one the rendered HTML carries.
    /// </summary>
    /// <param name="heading">The heading block.</param>
    /// <returns>The outline entry.</returns>
    private static OutlineHeading ToOutlineHeading(HeadingBlock heading)
    {
        HtmlAttributes attributes = heading.GetAttributes();
        int start = heading.Span.Start;
        return new OutlineHeading
        {
            Level = new HeadingLevel(heading.Level),
            Text = new HeadingText(InlineTextReader.Read(heading.Inline)),
            Anchor = new HeadingAnchor(attributes.Id ?? string.Empty),
            Position = new SourceOffset(start),
        };
    }

    #endregion
}
