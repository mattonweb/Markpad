namespace Markpad.Adapter.Markdown.Services;

using System.Text;
using Markdig.Extensions.Mathematics;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Reads the text a reader sees in a run of inlines, with the Markdown syntax and any HTML tags left out.
/// </summary>
internal static class InlineTextReader
{
    #region Public Methods

    /// <summary>
    /// Reads the plain text of a run of inlines.
    /// </summary>
    /// <param name="container">The inlines, such as a heading's; <see langword="null"/> for an empty heading.</param>
    /// <returns>The plain text.</returns>
    public static string Read(ContainerInline? container)
    {
        if (container is null)
        {
            return string.Empty;
        }

        StringBuilder text = new StringBuilder();
        foreach (LeafInline leaf in container.Descendants<LeafInline>())
        {
            text.Append(TextOf(leaf));
        }

        return text.ToString();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives the text one leaf inline shows. Raw HTML tags show nothing.
    /// </summary>
    /// <param name="leaf">The inline.</param>
    /// <returns>The text it shows.</returns>
    private static string TextOf(LeafInline leaf)
    {
        return leaf switch
        {
            LiteralInline literal =>
                literal.Content.ToString(),
            CodeInline code =>
                code.Content,
            HtmlEntityInline entity =>
                entity.Transcoded.ToString(),
            AutolinkInline autolink =>
                autolink.Url,
            MathInline math =>
                math.Content.ToString(),
            LineBreakInline =>
                " ",
            WikiLinkInline wikiLink =>
                wikiLink.Target.Label ?? wikiLink.Target.Written,
            TagInline tag =>
                tag.Text,
            _ =>
                string.Empty,
        };
    }

    #endregion
}
