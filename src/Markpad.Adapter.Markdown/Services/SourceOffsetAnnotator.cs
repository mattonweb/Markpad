namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.Linq;
using Markdig.Extensions.Footnotes;
using Markdig.Extensions.Yaml;
using Markdig.Renderers.Html;
using Markdig.Syntax;

/// <summary>
/// Marks each top-level block with where it starts in the text, so the page can keep the same part of a document in
/// view when it scrolls the editor or changes mode.
/// </summary>
internal static class SourceOffsetAnnotator
{
    #region Public Fields

    /// <summary>
    /// The attribute that holds a block's start offset in the rendered HTML.
    /// </summary>
    public const string AttributeName = "data-source-from";

    #endregion

    #region Public Methods

    /// <summary>
    /// Adds the start offset to every top-level block that renders where it stands in the text.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    public static void Annotate(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        foreach (Block block in document.Where(IsDrawnInPlace))
        {
            AnnotateBlock(block);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether a block's HTML appears where the block stands in the text. Front matter is drawn by
    /// <see cref="PropertiesSectionWriter"/>, link definitions draw nothing, and footnotes are gathered at the end
    /// under a span Markdig does not track.
    /// </summary>
    /// <param name="block">A top-level block.</param>
    /// <returns><see langword="true"/> when the block should carry its offset.</returns>
    private static bool IsDrawnInPlace(Block block)
    {
        return block is not YamlFrontMatterBlock and not LinkReferenceDefinitionGroup and not FootnoteGroup;
    }

    /// <summary>
    /// Adds the start offset to one block.
    /// </summary>
    /// <param name="block">The block.</param>
    private static void AnnotateBlock(Block block)
    {
        int start = block.Span.Start;
        HtmlAttributes attributes = block.GetAttributes();
        attributes.AddProperty(AttributeName, start.ToString(CultureInfo.InvariantCulture));
    }

    #endregion
}
