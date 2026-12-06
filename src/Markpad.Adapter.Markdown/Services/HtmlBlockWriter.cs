namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes pasted HTML's blocks as Markdown: paragraphs, headings, quotes, code blocks, rules, and the lists and tables
/// their own writers make. Text between blocks becomes a paragraph of its own; a block with nothing in it is dropped.
/// </summary>
internal static partial class HtmlBlockWriter
{
    #region Public Methods

    /// <summary>
    /// Writes an element's content as Markdown blocks.
    /// </summary>
    /// <param name="container">The element, such as the pasted document's body.</param>
    /// <returns>The blocks, in order.</returns>
    public static List<MarkdownBlock> Blocks(IElement container)
    {
        ArgumentNullException.ThrowIfNull(container);
        List<MarkdownBlock> blocks = [];
        List<INode> run = [];
        foreach (INode node in container.ChildNodes)
        {
            AddNode(blocks, run, node);
        }

        AddParagraph(blocks, run);
        return blocks;
    }

    /// <summary>
    /// Joins blocks with a blank line between each.
    /// </summary>
    /// <param name="blocks">The blocks.</param>
    /// <returns>The Markdown, with no blank line before or after it.</returns>
    public static string Join(IEnumerable<MarkdownBlock> blocks)
    {
        return string.Join("\n\n", blocks.Select(static block => block.Text));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Matches the start of a line Markdown would read as a heading, a quote, a list item, a rule or an underline.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"^(#{1,6}(\s|$)|>|[-+](\s|$)|=+$|-+$)", RegexOptions.None, 1000)]
    private static partial Regex MarkerStart();

    /// <summary>
    /// Matches the start of a line Markdown would read as a numbered list item; the second group is the delimiter.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"^(\d{1,9})([.)])(\s|$)", RegexOptions.None, 1000)]
    private static partial Regex NumberStart();

    /// <summary>
    /// Matches a run of spaces.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(" {2,}", RegexOptions.None, 1000)]
    private static partial Regex Spaces();

    /// <summary>
    /// Matches a code language in a class name, as Markdig, highlight.js and GitHub write it.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"^(?:language|lang|highlight-source)-([\w+#.-]+)$", RegexOptions.None, 1000)]
    private static partial Regex LanguageClass();

    /// <summary>
    /// Matches a run of backticks.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex("`+", RegexOptions.None, 1000)]
    private static partial Regex Backticks();

    /// <summary>
    /// Adds one node: inline content joins the paragraph being collected, and a block ends it and adds its own.
    /// </summary>
    /// <param name="blocks">The blocks so far.</param>
    /// <param name="run">The inline content since the last block.</param>
    /// <param name="node">The node.</param>
    private static void AddNode(List<MarkdownBlock> blocks, List<INode> run, INode node)
    {
        if (node is not IElement element || !HtmlFormatting.IsBlock(element))
        {
            run.Add(node);
            return;
        }

        AddParagraph(blocks, run);
        blocks.AddRange(Block(element));
    }

    /// <summary>
    /// Adds the inline content collected since the last block as a paragraph, unless it holds no text.
    /// </summary>
    /// <param name="blocks">The blocks so far.</param>
    /// <param name="run">The inline content, emptied.</param>
    private static void AddParagraph(List<MarkdownBlock> blocks, List<INode> run)
    {
        string text = Paragraph(HtmlInlineWriter.Write(run, InlineMarks.None));
        run.Clear();
        if (text.Length > 0)
        {
            blocks.Add(new MarkdownBlock { Text = text, Kind = MarkdownBlockKind.Paragraph });
        }
    }

    /// <summary>
    /// Writes one block element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>Its blocks: one, several for a container such as a <c>div</c>, or none when it holds nothing.</returns>
    private static IEnumerable<MarkdownBlock> Block(IElement element)
    {
        return element.LocalName switch
        {
            "h1" or "h2" or "h3" or "h4" or "h5" or "h6" =>
                Heading(element),
            "blockquote" =>
                Quote(element),
            "pre" =>
                [CodeBlock(element)],
            "ul" or "ol" =>
                [HtmlListWriter.Write(element)],
            "table" =>
                HtmlTableWriter.Write(element),
            "hr" =>
                [new MarkdownBlock { Text = "---", Kind = MarkdownBlockKind.Other }],
            _ =>
                Blocks(element),
        };
    }

    /// <summary>
    /// Writes a heading.
    /// </summary>
    /// <param name="element">The <c>h1</c> to <c>h6</c> element.</param>
    /// <returns>The heading, or nothing when it holds no text.</returns>
    private static IEnumerable<MarkdownBlock> Heading(IElement element)
    {
        string text = HtmlInlineWriter.WriteLine(element);
        int level = element.LocalName[1] - '0';
        string heading = new string('#', level) + " " + text;
        return text.Length == 0 ? [] : [new MarkdownBlock { Text = heading, Kind = MarkdownBlockKind.Other }];
    }

    /// <summary>
    /// Writes a quote, each of its lines behind a <c>&gt;</c>.
    /// </summary>
    /// <param name="element">The <c>blockquote</c> element.</param>
    /// <returns>The quote, or nothing when it holds no text.</returns>
    private static IEnumerable<MarkdownBlock> Quote(IElement element)
    {
        string inner = Join(Blocks(element));
        string[] lines = [.. inner.Split('\n').Select(static line => line.Length == 0 ? ">" : "> " + line)];
        string quote = string.Join("\n", lines);
        return inner.Length == 0 ? [] : [new MarkdownBlock { Text = quote, Kind = MarkdownBlockKind.Other }];
    }

    /// <summary>
    /// Writes preformatted text as a fenced code block, with its language when a class names one.
    /// </summary>
    /// <param name="element">The <c>pre</c> element.</param>
    /// <returns>The code block.</returns>
    private static MarkdownBlock CodeBlock(IElement element)
    {
        foreach (IElement lineBreak in element.QuerySelectorAll("br").ToArray())
        {
            lineBreak.ReplaceWith(element.Owner!.CreateTextNode("\n"));
        }

        string code = element.TextContent.Replace("\r\n", "\n", StringComparison.Ordinal).Replace(' ', ' ');
        int longest = Backticks().Matches(code).Select(static match => match.Length).DefaultIfEmpty(0).Max();
        string fence = new string('`', Math.Max(3, longest + 1));
        string body = code.TrimEnd('\n');
        string text = fence + Language(element) + "\n" + body + "\n" + fence;
        return new MarkdownBlock { Text = text, Kind = MarkdownBlockKind.Other };
    }

    /// <summary>
    /// Finds a code block's language in the classes of the <c>pre</c>, its <c>code</c> or the element around it.
    /// </summary>
    /// <param name="element">The <c>pre</c> element.</param>
    /// <returns>The language, or an empty string.</returns>
    private static string Language(IElement element)
    {
        IElement?[] candidates = [element, element.QuerySelector("code"), element.ParentElement];
        return candidates.OfType<IElement>()
            .SelectMany(static candidate => candidate.ClassList)
            .Select(static name => LanguageClass().Match(name))
            .Where(static match => match.Success)
            .Select(static match => match.Groups[1].Value)
            .FirstOrDefault() ?? string.Empty;
    }

    /// <summary>
    /// Turns inline Markdown into a paragraph's lines: spaces collapsed, each line trimmed, empty lines and a final
    /// hard break dropped, and the start of each line escaped where Markdown would read it as a block.
    /// </summary>
    /// <param name="inline">The inline Markdown.</param>
    /// <returns>The paragraph, or an empty string when it holds no text.</returns>
    private static string Paragraph(string inline)
    {
        string[] lines = [.. Spaces().Replace(inline, " ").Split('\n')
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0 && line != "\\")
            .Select(static line => EscapeStart(line))];
        string text = string.Join("\n", lines);
        return text.EndsWith('\\') ? text[..^1].TrimEnd() : text;
    }

    /// <summary>
    /// Escapes the start of a line that Markdown would read as a block rather than text.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The line, with a backslash where one is needed.</returns>
    private static string EscapeStart(string line)
    {
        Match number = NumberStart().Match(line);
        if (number.Success)
        {
            return line.Insert(number.Groups[2].Index, "\\");
        }

        return MarkerStart().IsMatch(line) ? "\\" + line : line;
    }

    #endregion Private Methods
}
