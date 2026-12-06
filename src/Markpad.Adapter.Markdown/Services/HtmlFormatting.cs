namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// What pasted HTML's elements mean for Markdown: which are blocks, which formatting each opens by its tag or its
/// style, which addresses are worth keeping, and whether a paste holds any formatting at all.
/// </summary>
internal static partial class HtmlFormatting
{
    #region Private Fields

    /// <summary>
    /// The elements Markdown has syntax for, and math as KaTeX draws it: a paste holding none of them, and no bold or
    /// italic style, is plain text.
    /// </summary>
    private const string Formatted =
        "h1, h2, h3, h4, h5, h6, strong, b, em, i, s, del, strike, a[href], ul, ol, blockquote, pre, code, table, img, "
        + "hr, .katex";

    /// <summary>
    /// The elements that stand on lines of their own.
    /// </summary>
    private static readonly HashSet<string> Blocks = new HashSet<string>(StringComparer.Ordinal)
    {
        "address", "article", "aside", "blockquote", "body", "center", "dd", "details", "div", "dl", "dt",
        "fieldset", "figcaption", "figure", "footer", "form", "h1", "h2", "h3", "h4", "h5", "h6", "header", "hr",
        "li", "main", "nav", "ol", "p", "pre", "section", "summary", "table", "ul",
    };

    #endregion Private Fields

    #region Public Methods

    /// <summary>
    /// Tells whether pasted HTML holds formatting Markdown can write. A copy from a code editor does not: its colors
    /// and preformatted lines are better pasted as the plain text beside them, which keeps every space.
    /// </summary>
    /// <param name="document">The pasted document, normalized.</param>
    /// <returns>Whether it is worth writing as Markdown.</returns>
    public static bool Has(IDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        IElement[] elements = [.. document.QuerySelectorAll("body *")];
        if (elements.Any(static element => IsCodeEditorLine(element)))
        {
            return false;
        }

        return document.QuerySelector(Formatted) is not null
            || elements.Any(static element => MarksOf(element) != InlineMarks.None);
    }

    /// <summary>
    /// Tells whether an element stands on lines of its own.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether it is a block.</returns>
    public static bool IsBlock(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Blocks.Contains(element.LocalName);
    }

    /// <summary>
    /// Gets the formatting an element opens, by its tag or by its style, as Google Docs and Word write it.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The formatting.</returns>
    public static InlineMarks MarksOf(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        string style = element.GetAttribute("style") ?? string.Empty;
        InlineMarks byTag = element.LocalName switch
        {
            "strong" or "b" =>
                InlineMarks.Strong,
            "em" or "i" =>
                InlineMarks.Emphasis,
            "s" or "del" or "strike" =>
                InlineMarks.Strike,
            _ =>
                InlineMarks.None,
        };
        return byTag | StyleMarks(style);
    }

    /// <summary>
    /// Gets an address worth keeping in Markdown: not empty, not script, and not data written into the HTML.
    /// </summary>
    /// <param name="address">The <c>href</c> or <c>src</c>.</param>
    /// <returns>The address, trimmed; or <see langword="null"/>.</returns>
    public static string? Address(string? address)
    {
        string trimmed = Whitespace().Replace(address ?? string.Empty, string.Empty);
        bool dropped = trimmed.Length == 0
            || trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase);
        return dropped ? null : trimmed;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Matches a bold weight in a style: <c>bold</c>, <c>bolder</c>, or 600 and over.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"font-weight:\s*(bold|[6-9]00)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex BoldStyle();

    /// <summary>
    /// Matches an italic style.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"font-style:\s*italic", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex ItalicStyle();

    /// <summary>
    /// Matches a line-through style.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"text-decoration(-line)?:[^;]*line-through", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex StrikeStyle();

    /// <summary>
    /// Matches a preformatted style: <c>pre</c> exactly, as code editors write it, not the <c>pre-wrap</c> Google Docs
    /// puts on every run of text.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"white-space:\s*pre\s*(;|$)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex PreformattedStyle();

    /// <summary>
    /// Matches whitespace, which an address may not hold.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"\s+", RegexOptions.None, 1000)]
    private static partial Regex Whitespace();

    /// <summary>
    /// Gets the formatting a style sets.
    /// </summary>
    /// <param name="style">The style attribute.</param>
    /// <returns>The formatting.</returns>
    private static InlineMarks StyleMarks(string style)
    {
        InlineMarks strong = BoldStyle().IsMatch(style) ? InlineMarks.Strong : InlineMarks.None;
        InlineMarks emphasis = ItalicStyle().IsMatch(style) ? InlineMarks.Emphasis : InlineMarks.None;
        InlineMarks strike = StrikeStyle().IsMatch(style) ? InlineMarks.Strike : InlineMarks.None;
        return strong | emphasis | strike;
    }

    /// <summary>
    /// Tells whether an element is a line as a code editor copies it: preformatted by its style, but not a
    /// <c>pre</c> or <c>code</c> element, nor inside one, as a web page's code block is.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsCodeEditorLine(IElement element)
    {
        bool preformatted = PreformattedStyle().IsMatch(element.GetAttribute("style") ?? string.Empty);
        return preformatted && element.Closest("pre, code") is null;
    }

    #endregion Private Methods
}
