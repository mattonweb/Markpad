namespace Markpad.Adapter.Markdown.Parsers;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Markdig.Helpers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// Finishes the Obsidian syntax once Markdig has parsed a document: a quote that starts with a callout marker
/// becomes a <see cref="CalloutBlock"/>, and a paragraph that holds only an embed of a note becomes a
/// <see cref="NoteEmbedBlock"/>. A heading that holds a tag or a wikilink gets its anchor again, since Markdig's
/// identifiers leave out the inlines it does not know.
/// </summary>
internal static class ObsidianDocumentProcessor
{
    #region Public Methods

    /// <summary>
    /// Finishes one document.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    public static void Process(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ParagraphBlock[] paragraphs = document.Descendants<ParagraphBlock>().ToArray();
        foreach (ParagraphBlock paragraph in paragraphs)
        {
            if (paragraph.Inline?.FirstChild is CalloutMarkerInline marker && paragraph.Parent is QuoteBlock quote)
            {
                MakeCallout(quote, paragraph, marker);
            }
        }

        foreach (ParagraphBlock paragraph in paragraphs)
        {
            if (paragraph.Parent is not null && SoleNoteEmbed(paragraph) is EmbedInline embed)
            {
                Replace(paragraph, new NoteEmbedBlock(paragraph.Parser)
                {
                    Target = embed.Target,
                    Span = paragraph.Span,
                    Line = paragraph.Line,
                    Column = paragraph.Column,
                });
            }
        }

        NameHeadings(document);
    }

    /// <summary>
    /// Trims the spaces from the end of a literal, and from its source span.
    /// </summary>
    /// <param name="literal">The literal.</param>
    public static void Trim(LiteralInline literal)
    {
        ArgumentNullException.ThrowIfNull(literal);
        int length = literal.Content.Length;
        literal.Content.TrimEnd();
        literal.Span = new SourceSpan(literal.Span.Start, literal.Span.End - (length - literal.Content.Length));
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives each heading that holds a tag or a wikilink the GitHub anchor of all its text, numbered when another
    /// heading already has it.
    /// </summary>
    /// <param name="document">The document.</param>
    private static void NameHeadings(MarkdownDocument document)
    {
        HeadingBlock[] headings = document.Descendants<HeadingBlock>().ToArray();
        HashSet<string> taken = headings
            .Select(static heading => heading.TryGetAttributes()?.Id)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        foreach (HeadingBlock heading in headings.Where(HoldsObsidianText))
        {
            string anchor = Unique(LinkHelper.UrilizeAsGfm(InlineTextReader.Read(heading.Inline)), taken);
            taken.Add(anchor);
            heading.GetAttributes().Id = anchor;
        }
    }

    /// <summary>
    /// Tells whether a heading holds text Markdig's identifiers leave out.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <returns>Whether it holds a tag or a wikilink.</returns>
    private static bool HoldsObsidianText(HeadingBlock heading)
    {
        return heading.Inline is { } inlines &&
            inlines.Descendants<Inline>().Any(static inline => inline is TagInline or WikiLinkInline);
    }

    /// <summary>
    /// Numbers an anchor another heading already has, as GitHub does: <c>-1</c>, <c>-2</c> and on.
    /// </summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="taken">The anchors the document's headings have.</param>
    /// <returns>An anchor no heading has.</returns>
    private static string Unique(string anchor, HashSet<string> taken)
    {
        string unique = anchor;
        int number = 0;
        while (taken.Contains(unique))
        {
            number++;
            unique = anchor + "-" + number.ToString(CultureInfo.InvariantCulture);
        }

        return unique;
    }

    /// <summary>
    /// Puts a block in another's place.
    /// </summary>
    /// <param name="old">The block to replace, which has a parent.</param>
    /// <param name="replacement">The block to put in its place.</param>
    private static void Replace(Block old, Block replacement)
    {
        ContainerBlock parent = old.Parent!;
        int index = parent.IndexOf(old);
        parent.RemoveAt(index);
        parent.Insert(index, replacement);
    }

    /// <summary>
    /// Finds the embed of a note a paragraph holds, when it holds nothing else but spaces.
    /// </summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The embed, or <see langword="null"/>.</returns>
    private static EmbedInline? SoleNoteEmbed(ParagraphBlock paragraph)
    {
        EmbedInline? found = null;
        for (Inline? inline = paragraph.Inline?.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            if (inline is EmbedInline { IsImage: false } embed && found is null)
            {
                found = embed;
            }
            else if (inline is not LiteralInline literal || !literal.Content.IsEmptyOrWhitespace())
            {
                return null;
            }
        }

        return found;
    }

    /// <summary>
    /// Turns a quote into a callout: the marker and the title after it leave the first paragraph, which goes too
    /// when nothing else was in it, and the quote's blocks move into the callout.
    /// </summary>
    /// <param name="quote">The quote.</param>
    /// <param name="paragraph">Its first paragraph, which starts with the marker.</param>
    /// <param name="marker">The marker.</param>
    private static void MakeCallout(QuoteBlock quote, ParagraphBlock paragraph, CalloutMarkerInline marker)
    {
        marker.Remove();
        ContainerInline title = TakeFirstLine(paragraph.Inline!);
        CalloutBlock callout = new CalloutBlock(quote.Parser)
        {
            Kind = marker.Kind,
            Written = marker.Written,
            Fold = marker.Fold,
            MarkerSpan = marker.Span,
            Title = HasText(title) ? title : null,
            QuoteChar = quote.QuoteChar,
            Span = quote.Span,
            Line = quote.Line,
            Column = quote.Column,
        };
        if (paragraph.Inline!.FirstChild is null)
        {
            quote.Remove(paragraph);
        }

        while (quote.Count > 0)
        {
            Block child = quote[0];
            quote.RemoveAt(0);
            callout.Add(child);
        }

        Replace(quote, callout);
    }

    /// <summary>
    /// Takes the inlines of a paragraph's first line, and the line break after them, out of the paragraph.
    /// </summary>
    /// <param name="inlines">The paragraph's inlines.</param>
    /// <returns>The first line's inlines, with the spaces around them trimmed.</returns>
    private static ContainerInline TakeFirstLine(ContainerInline inlines)
    {
        ContainerInline line = new ContainerInline();
        Inline? current = inlines.FirstChild;
        while (current is not null && current is not LineBreakInline)
        {
            Inline? next = current.NextSibling;
            current.Remove();
            line.AppendChild(current);
            current = next;
        }

        current?.Remove();
        if (line.FirstChild is LiteralInline first)
        {
            int length = first.Content.Length;
            first.Content.TrimStart();
            first.Span = new SourceSpan(first.Span.Start + (length - first.Content.Length), first.Span.End);
        }

        if (line.LastChild is LiteralInline last)
        {
            Trim(last);
        }

        return line;
    }

    /// <summary>
    /// Tells whether inlines show anything.
    /// </summary>
    /// <param name="inlines">The inlines.</param>
    /// <returns><see langword="false"/> when there are none, or only spaces.</returns>
    private static bool HasText(ContainerInline inlines)
    {
        for (Inline? inline = inlines.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            if (inline is not LiteralInline literal || !literal.Content.IsEmptyOrWhitespace())
            {
                return true;
            }
        }

        return false;
    }

    #endregion
}
