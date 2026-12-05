namespace Markpad.Adapter.Markdown.Parsers;

using System;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

/// <summary>
/// Parses a block's identifier, written <c>^block-id</c> after a space at the very end of a paragraph, a heading's
/// line or a list item (PRD OBS-9). The block takes <c>^block-id</c> as its <c>id</c>, which is what
/// <c>[[Note#^block-id]]</c> links to, and the space before the marker is dropped. In a list item the item takes it,
/// since a tight list writes no paragraph; a heading keeps its own anchor, so the marker there stays text.
/// </summary>
internal sealed class BlockReferenceParser : InlineParser
{
    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="BlockReferenceParser"/> class.
    /// </summary>
    public BlockReferenceParser()
    {
        this.OpeningCharacters = ['^'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        ArgumentNullException.ThrowIfNull(processor);
        string text = slice.Text;
        int start = slice.Start;
        if (start == 0 || !char.IsWhiteSpace(text[start - 1]) || processor.Block is null or HeadingBlock)
        {
            return false;
        }

        int end = start + 1;
        while (end <= slice.End && (char.IsAsciiLetterOrDigit(text[end]) || text[end] == '-'))
        {
            end++;
        }

        if (end == start + 1 || end <= slice.End)
        {
            return false;
        }

        int from = processor.GetSourcePosition(start, out int line, out int column);
        Block block = processor.Block.Parent is ListItemBlock item && item[0] == processor.Block
            ? item
            : processor.Block;
        block.GetAttributes().Id = text.Substring(start, end - start);
        if (processor.Inline is LiteralInline before)
        {
            ObsidianDocumentProcessor.Trim(before);
        }

        processor.Inline = new BlockReferenceInline
        {
            Span = new SourceSpan(from, from + (end - start) - 1),
            Line = line,
            Column = column,
        };
        slice.Start = end;
        return true;
    }

    #endregion
}
