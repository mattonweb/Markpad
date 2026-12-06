namespace Markpad.Adapter.Markdown.Services;

using System.Collections.Generic;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Turns pasted HTML into Markdown (docs/SDD.md section 4.5). It parses the HTML as a browser would, undoes what Word
/// and Google Docs write, and writes the blocks and inline formatting that are left. HTML with no formatting gives no
/// Markdown, so the paste's plain text is used instead.
/// </summary>
internal sealed class HtmlConverter : IHtmlConverter
{
    #region Public Methods

    /// <inheritdoc/>
    public PastedMarkdown? ToMarkdown(PastedHtml html)
    {
        HtmlParser parser = new HtmlParser();
        IHtmlDocument document = parser.ParseDocument(html.Value);
        ExternalHtmlNormalizer.Normalize(document);
        if (document.Body is null || !HtmlFormatting.Has(document))
        {
            return null;
        }

        List<MarkdownBlock> blocks = HtmlBlockWriter.Blocks(document.Body);
        string markdown = HtmlBlockWriter.Join(blocks);
        bool inline = blocks.Count == 1 && blocks[0].Kind == MarkdownBlockKind.Paragraph;
        return markdown.Length == 0
            ? null
            : new PastedMarkdown { Markdown = new MarkdownSource(markdown), IsInline = inline };
    }

    #endregion Public Methods
}
