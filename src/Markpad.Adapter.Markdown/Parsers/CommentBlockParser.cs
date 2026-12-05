namespace Markpad.Adapter.Markdown.Parsers;

using System;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// Parses a comment that starts a line with <c>%%</c> (PRD OBS-6). A line that closes it again, as
/// <c>%%note to self%%</c>, is a comment of one line; text after that closing <c>%%</c> makes the line a paragraph
/// with a comment in it instead. Otherwise the comment runs to the first line holding <c>%%</c>, or to the end of the
/// document, as in Obsidian.
/// </summary>
internal sealed class CommentBlockParser : BlockParser
{
    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentBlockParser"/> class.
    /// </summary>
    public CommentBlockParser()
    {
        this.OpeningCharacters = ['%'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        ArgumentNullException.ThrowIfNull(processor);
        StringSlice line = processor.Line;
        string text = line.Text;
        if (processor.IsCodeIndent || line.Start + 1 > line.End || text[line.Start + 1] != '%')
        {
            return BlockState.None;
        }

        int close = IndexOfMarker(line, line.Start + 2);
        if (close >= 0 && !text.AsSpan(close + 2, line.End - close - 1).IsWhiteSpace())
        {
            return BlockState.None;
        }

        processor.NewBlocks.Push(new CommentBlock(this)
        {
            Span = new SourceSpan(line.Start, line.End),
            Line = processor.LineIndex,
            Column = processor.Column,
        });
        return close >= 0 ? BlockState.BreakDiscard : BlockState.ContinueDiscard;
    }

    /// <inheritdoc/>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(block);
        StringSlice line = processor.Line;
        block.UpdateSpanEnd(Math.Max(line.End, block.Span.End));
        return IndexOfMarker(line, line.Start) >= 0 ? BlockState.BreakDiscard : BlockState.ContinueDiscard;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Finds <c>%%</c> in a line.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="from">Where to start looking.</param>
    /// <returns>Where it starts, or -1 when the line has none from there.</returns>
    private static int IndexOfMarker(StringSlice line, int from)
    {
        int length = line.End - from;
        if (length < 1)
        {
            return -1;
        }

        int found = line.Text.IndexOf("%%", from, length + 1, StringComparison.Ordinal);
        return found;
    }

    #endregion
}
