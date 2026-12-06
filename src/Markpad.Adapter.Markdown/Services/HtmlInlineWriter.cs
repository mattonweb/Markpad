namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes the inline content of pasted HTML as Markdown: text with its Markdown characters escaped, emphasis,
/// strikethrough, code, links, images, math and line breaks. Whitespace collapses as a browser shows it; the block
/// writer trims each line and drops what is left of it.
/// </summary>
internal static partial class HtmlInlineWriter
{
    #region Public Fields

    /// <summary>
    /// A hard line break: a backslash at the end of the line.
    /// </summary>
    public const string HardBreak = "\\\n";

    #endregion Public Fields

    #region Private Fields

    /// <summary>
    /// The elements whose content is not text the reader sees.
    /// </summary>
    private static readonly HashSet<string> Hidden = new HashSet<string>(StringComparer.Ordinal)
    {
        "script", "style", "head", "title", "meta", "link", "template", "noscript", "svg", "iframe", "object",
        "canvas", "video", "audio", "button", "select", "textarea", "input",
    };

    /// <summary>
    /// The elements that hold code.
    /// </summary>
    private static readonly HashSet<string> CodeElements = new HashSet<string>(StringComparer.Ordinal)
    {
        "code", "kbd", "samp", "tt",
    };

    #endregion Private Fields

    #region Public Methods

    /// <summary>
    /// Writes nodes as inline Markdown.
    /// </summary>
    /// <param name="nodes">The nodes.</param>
    /// <param name="marks">The formatting already open around them.</param>
    /// <returns>The Markdown, which may hold hard breaks and runs of spaces.</returns>
    public static string Write(IEnumerable<INode> nodes, InlineMarks marks)
    {
        return string.Concat(nodes.Select(node => WriteNode(node, marks)));
    }

    /// <summary>
    /// Writes an element's content as one line, as a heading or a table cell holds it.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The Markdown, on one line, trimmed.</returns>
    public static string WriteLine(IElement element)
    {
        string text = Write(element.ChildNodes, InlineMarks.None).Replace(HardBreak, " ", StringComparison.Ordinal);
        return Spaces().Replace(text.Replace('\n', ' '), " ").Trim();
    }

    /// <summary>
    /// Escapes the characters Markdown would read as formatting, so pasted text stays text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The escaped text.</returns>
    public static string Escape(string text)
    {
        StringBuilder escaped = new StringBuilder(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            EscapeAt(escaped, text, index);
        }

        return escaped.ToString();
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Matches a run of spaces.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(" {2,}", RegexOptions.None, 1000)]
    private static partial Regex Spaces();

    /// <summary>
    /// Matches whitespace other than a no-break space.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"[^\S ]+", RegexOptions.None, 1000)]
    private static partial Regex Whitespace();

    /// <summary>
    /// Matches a run of backticks.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex("`+", RegexOptions.None, 1000)]
    private static partial Regex Backticks();

    /// <summary>
    /// Writes one node.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="marks">The formatting already open around it.</param>
    /// <returns>The Markdown.</returns>
    private static string WriteNode(INode node, InlineMarks marks)
    {
        return node switch
        {
            IText text =>
                Escape(Whitespace().Replace(text.Data, " ").Replace(' ', ' ')),
            IElement element =>
                WriteElement(element, marks),
            _ =>
                string.Empty,
        };
    }

    /// <summary>
    /// Writes one element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="marks">The formatting already open around it.</param>
    /// <returns>The Markdown.</returns>
    private static string WriteElement(IElement element, InlineMarks marks)
    {
        if (Hidden.Contains(element.LocalName))
        {
            return string.Empty;
        }

        return element switch
        {
            _ when element.ClassList.Contains("katex") =>
                Math(element),
            _ when element.LocalName == "br" =>
                HardBreak,
            _ when element.LocalName == "img" =>
                Image(element),
            _ when element.LocalName == "a" =>
                Link(element, marks),
            _ when CodeElements.Contains(element.LocalName) =>
                Code(element.TextContent),
            _ when HtmlFormatting.IsBlock(element) =>
                " " + Styled(element, marks) + " ",
            _ =>
                Styled(element, marks),
        };
    }

    /// <summary>
    /// Writes an element that may open emphasis or strikethrough, as its tag or its style says.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="marks">The formatting already open around it.</param>
    /// <returns>The Markdown.</returns>
    private static string Styled(IElement element, InlineMarks marks)
    {
        InlineMarks added = HtmlFormatting.MarksOf(element) & ~marks;
        string inner = Write(element.ChildNodes, marks | added);
        return Wrap(inner, added);
    }

    /// <summary>
    /// Wraps text in the delimiters of the formatting it adds, keeping its outer spaces outside them, since Markdown
    /// does not read <c>** bold **</c> as bold.
    /// </summary>
    /// <param name="inner">The text.</param>
    /// <param name="added">The formatting it adds.</param>
    /// <returns>The wrapped text.</returns>
    private static string Wrap(string inner, InlineMarks added)
    {
        string core = inner.Trim();
        if (added == InlineMarks.None || core.Length == 0)
        {
            return inner;
        }

        string open = Delimiters(added);
        string close = new string([.. open.Reverse()]);
        int leading = inner.Length - inner.TrimStart().Length;
        string before = inner[..leading];
        string after = inner[inner.TrimEnd().Length..];
        return before + open + core + close + after;
    }

    /// <summary>
    /// Gets the opening delimiters of some formatting, strong outermost.
    /// </summary>
    /// <param name="marks">The formatting.</param>
    /// <returns>The delimiters.</returns>
    private static string Delimiters(InlineMarks marks)
    {
        string strong = marks.HasFlag(InlineMarks.Strong) ? "**" : string.Empty;
        string emphasis = marks.HasFlag(InlineMarks.Emphasis) ? "*" : string.Empty;
        string strike = marks.HasFlag(InlineMarks.Strike) ? "~~" : string.Empty;
        return strong + emphasis + strike;
    }

    /// <summary>
    /// Writes a link, or only its text when its address is not one to follow or it sits inside another link.
    /// </summary>
    /// <param name="element">The <c>a</c> element.</param>
    /// <param name="marks">The formatting already open around it.</param>
    /// <returns>The Markdown.</returns>
    private static string Link(IElement element, InlineMarks marks)
    {
        string text = Write(element.ChildNodes, marks | InlineMarks.Link).Trim();
        string? address = HtmlFormatting.Address(element.GetAttribute("href"));
        if (address is null || text.Length == 0 || marks.HasFlag(InlineMarks.Link))
        {
            return text;
        }

        return "[" + text + "](" + Destination(address) + ")";
    }

    /// <summary>
    /// Writes an image, or its description when its address is not one to keep, such as data written into the HTML.
    /// </summary>
    /// <param name="element">The <c>img</c> element.</param>
    /// <returns>The Markdown.</returns>
    private static string Image(IElement element)
    {
        string description = Escape(element.GetAttribute("alt") ?? string.Empty).Trim();
        string? address = HtmlFormatting.Address(element.GetAttribute("src"));
        return address is null ? description : "![" + description + "](" + Destination(address) + ")";
    }

    /// <summary>
    /// Writes math that KaTeX drew, as Markpad's Read mode does, from the TeX it keeps beside the drawing.
    /// </summary>
    /// <param name="element">The <c>katex</c> element.</param>
    /// <returns>The TeX between dollar signs, two for display math; or nothing when the TeX is missing.</returns>
    private static string Math(IElement element)
    {
        string? tex = element.QuerySelector("annotation[encoding=\"application/x-tex\"]")?.TextContent.Trim();
        string fence = element.ParentElement?.ClassList.Contains("katex-display") == true ? "$$" : "$";
        return string.IsNullOrEmpty(tex) ? string.Empty : fence + tex + fence;
    }

    /// <summary>
    /// Writes code as a code span, fenced with more backticks than it holds in a row.
    /// </summary>
    /// <param name="code">The code.</param>
    /// <returns>The code span, or nothing for empty code.</returns>
    private static string Code(string code)
    {
        string text = code.Replace('\n', ' ').Replace(' ', ' ');
        if (text.Trim().Length == 0)
        {
            return string.Empty;
        }

        int longest = Backticks().Matches(text).Select(static match => match.Length).DefaultIfEmpty(0).Max();
        string fence = new string('`', longest + 1);
        string padding = text.StartsWith('`') || text.EndsWith('`') ? " " : string.Empty;
        return fence + padding + text + padding + fence;
    }

    /// <summary>
    /// Writes a link's or an image's address, in angle brackets when it holds a space or a bracket.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns>The destination.</returns>
    private static string Destination(string address)
    {
        bool plain = !address.Any(static character => character is ' ' or '(' or ')' or '<' or '>');
        return plain ? address : "<" + address.Replace("<", "%3C", StringComparison.Ordinal)
            .Replace(">", "%3E", StringComparison.Ordinal) + ">";
    }

    /// <summary>
    /// Appends one character of text, escaped if Markdown would read it as formatting there.
    /// </summary>
    /// <param name="escaped">The text so far.</param>
    /// <param name="text">The whole text.</param>
    /// <param name="index">The character's index.</param>
    private static void EscapeAt(StringBuilder escaped, string text, int index)
    {
        char character = text[index];
        if (NeedsEscape(text, index))
        {
            escaped.Append('\\');
        }

        escaped.Append(character);
    }

    /// <summary>
    /// Tells whether a character of text would read as Markdown. An underscore inside a word does not, as in
    /// <c>snake_case</c>; an angle bracket does only where it could open a tag.
    /// </summary>
    /// <param name="text">The whole text.</param>
    /// <param name="index">The character's index.</param>
    /// <returns>Whether it needs a backslash.</returns>
    private static bool NeedsEscape(string text, int index)
    {
        char next = index + 1 < text.Length ? text[index + 1] : ' ';
        char previous = index > 0 ? text[index - 1] : ' ';
        return text[index] switch
        {
            '\\' or '`' or '*' or '[' or ']' or '$' or '~' =>
                true,
            '_' =>
                !char.IsLetterOrDigit(previous) || !char.IsLetterOrDigit(next),
            '<' =>
                char.IsLetter(next) || next is '/' or '!' or '?',
            _ =>
                false,
        };
    }

    #endregion Private Methods
}
