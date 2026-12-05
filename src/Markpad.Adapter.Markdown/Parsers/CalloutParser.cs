namespace Markpad.Adapter.Markdown.Parsers;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Parses a callout's marker, written <c>[!kind]</c> with an optional <c>-</c> or <c>+</c>, at the very start of a
/// quote, nested or not (PRD OBS-4). It replaces Markdig's alert extension, which takes only GitHub's form: no title,
/// no folding, and no callout inside another. The quote becomes a <see cref="CalloutBlock"/> once the document is
/// parsed (<see cref="ObsidianDocumentProcessor"/>).
/// </summary>
internal sealed class CalloutParser : InlineParser
{
    #region Private Fields

    /// <summary>
    /// Each kind and alias Obsidian accepts, in lowercase, with the kind it names. GitHub's <c>important</c> and
    /// <c>caution</c> keep their own kinds rather than Obsidian's aliases, so GitHub's alerts look as on GitHub.
    /// </summary>
    private static readonly FrozenDictionary<string, CalloutKind> Kinds = new Dictionary<string, CalloutKind>
    {
        ["note"] = CalloutKind.Note,
        ["abstract"] = CalloutKind.Abstract,
        ["summary"] = CalloutKind.Abstract,
        ["tldr"] = CalloutKind.Abstract,
        ["info"] = CalloutKind.Info,
        ["todo"] = CalloutKind.Todo,
        ["tip"] = CalloutKind.Tip,
        ["hint"] = CalloutKind.Tip,
        ["important"] = CalloutKind.Important,
        ["success"] = CalloutKind.Success,
        ["check"] = CalloutKind.Success,
        ["done"] = CalloutKind.Success,
        ["question"] = CalloutKind.Question,
        ["help"] = CalloutKind.Question,
        ["faq"] = CalloutKind.Question,
        ["warning"] = CalloutKind.Warning,
        ["attention"] = CalloutKind.Warning,
        ["caution"] = CalloutKind.Caution,
        ["failure"] = CalloutKind.Failure,
        ["fail"] = CalloutKind.Failure,
        ["missing"] = CalloutKind.Failure,
        ["danger"] = CalloutKind.Danger,
        ["error"] = CalloutKind.Danger,
        ["bug"] = CalloutKind.Bug,
        ["example"] = CalloutKind.Example,
        ["quote"] = CalloutKind.Quote,
        ["cite"] = CalloutKind.Quote,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="CalloutParser"/> class.
    /// </summary>
    public CalloutParser()
    {
        this.OpeningCharacters = ['['];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        ArgumentNullException.ThrowIfNull(processor);
        if (!StartsQuote(processor.Block))
        {
            return false;
        }

        string text = slice.Text;
        int start = slice.Start;
        int kindEnd = start + 2;
        while (kindEnd <= slice.End && (char.IsAsciiLetterOrDigit(text[kindEnd]) || text[kindEnd] is '-' or '_'))
        {
            kindEnd++;
        }

        if (start + 1 > slice.End || text[start + 1] != '!' || kindEnd == start + 2 || kindEnd > slice.End ||
            text[kindEnd] != ']')
        {
            return false;
        }

        int end = kindEnd + 1;
        CalloutFold fold = FoldAt(text, end, slice.End);
        end += fold == CalloutFold.None ? 0 : 1;
        if (end <= slice.End && !char.IsWhiteSpace(text[end]))
        {
            return false;
        }

        string written = text.Substring(start + 2, kindEnd - start - 2);
        int from = processor.GetSourcePosition(start, out int line, out int column);
        processor.Inline = new CalloutMarkerInline
        {
            Kind = Kinds.GetValueOrDefault(written, CalloutKind.Note),
            Written = written,
            Fold = fold,
            Span = new SourceSpan(from, from + (end - start) - 1),
            Line = line,
            Column = column,
        };
        slice.Start = end;
        return true;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether the inlines being parsed start a quote: the quote's first paragraph, with nothing parsed yet.
    /// </summary>
    /// <param name="block">The block whose inlines are being parsed.</param>
    /// <returns>Whether they do.</returns>
    private static bool StartsQuote(LeafBlock? block)
    {
        if (block is not ParagraphBlock paragraph || paragraph.Inline?.FirstChild is not null)
        {
            return false;
        }

        return paragraph.Parent is QuoteBlock quote && quote.Count > 0 && ReferenceEquals(quote[0], paragraph);
    }

    /// <summary>
    /// Reads the fold sign after a callout's kind.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">Where the sign would be.</param>
    /// <param name="end">The last position in the slice.</param>
    /// <returns>How the callout folds.</returns>
    private static CalloutFold FoldAt(string text, int position, int end)
    {
        if (position > end)
        {
            return CalloutFold.None;
        }

        return text[position] switch
        {
            '-' =>
                CalloutFold.Collapsed,
            '+' =>
                CalloutFold.Expanded,
            _ =>
                CalloutFold.None,
        };
    }

    #endregion
}
