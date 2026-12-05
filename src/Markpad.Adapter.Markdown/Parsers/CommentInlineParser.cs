namespace Markpad.Adapter.Markdown.Parsers;

using System;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// Parses a comment inside a paragraph, written <c>%%text%%</c>, which may run over several of the paragraph's lines
/// (PRD OBS-6). Without a closing <c>%%</c> in the paragraph, the text stays as written.
/// </summary>
internal sealed class CommentInlineParser : InlineParser
{
    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentInlineParser"/> class.
    /// </summary>
    public CommentInlineParser()
    {
        this.OpeningCharacters = ['%'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        ArgumentNullException.ThrowIfNull(processor);
        string text = slice.Text;
        int start = slice.Start;
        if (start + 1 > slice.End || text[start + 1] != '%')
        {
            return false;
        }

        int close = text.IndexOf("%%", start + 2, StringComparison.Ordinal);
        if (close < 0 || close + 1 > slice.End)
        {
            return false;
        }

        int from = processor.GetSourcePosition(start, out int line, out int column);
        int to = processor.GetSourcePosition(close + 1);
        processor.Inline = new CommentInline { Span = new SourceSpan(from, to), Line = line, Column = column };
        slice.Start = close + 2;
        return true;
    }

    #endregion
}
