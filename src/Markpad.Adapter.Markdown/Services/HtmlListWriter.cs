namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.Linq;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes a pasted list as a Markdown list: a bullet or a number before each item, a task box where the item has a
/// checkbox, and each item's further lines and nested lists indented under its text.
/// </summary>
internal static class HtmlListWriter
{
    #region Public Methods

    /// <summary>
    /// Writes a list.
    /// </summary>
    /// <param name="list">The <c>ul</c> or <c>ol</c> element.</param>
    /// <returns>The list, its items on consecutive lines.</returns>
    public static MarkdownBlock Write(IElement list)
    {
        ArgumentNullException.ThrowIfNull(list);
        bool numbered = list.LocalName == "ol";
        int start = int.TryParse(list.GetAttribute("start"), CultureInfo.InvariantCulture, out int first) ? first : 1;
        IElement[] children = [.. list.Children.Where(static child => child.LocalName is "li" or "ul" or "ol")];
        string[] items = [.. children.Select((child, index) => Child(children, index, numbered, start))];
        string text = string.Join("\n", items.Where(static item => item.Length > 0));
        return new MarkdownBlock { Text = text, Kind = MarkdownBlockKind.List };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes one child of a list: an item, or a list written straight inside the list, which belongs to the item
    /// before it.
    /// </summary>
    /// <param name="children">The list's items and lists.</param>
    /// <param name="index">The child's index.</param>
    /// <param name="numbered">Whether the list is numbered.</param>
    /// <param name="start">The first item's number.</param>
    /// <returns>The child's lines.</returns>
    private static string Child(IElement[] children, int index, bool numbered, int start)
    {
        int items = children.Take(index).Count(static child => child.LocalName == "li");
        IElement child = children[index];
        if (child.LocalName == "li")
        {
            return Item(child, Marker(numbered, start + items));
        }

        string nested = Write(child).Text;
        return Indent(new string(' ', Marker(numbered, start + Math.Max(0, items - 1)).Length), nested, string.Empty);
    }

    /// <summary>
    /// Writes one item.
    /// </summary>
    /// <param name="item">The <c>li</c> element.</param>
    /// <param name="marker">Its bullet or number, with the space after it.</param>
    /// <returns>The item's lines.</returns>
    private static string Item(IElement item, string marker)
    {
        string task = TaskBox(item);
        MarkdownBlock[] blocks = [.. HtmlBlockWriter.Blocks(item)];
        string body = string.Concat(blocks.Select((block, index) => Separator(block, index) + block.Text));
        string indent = new string(' ', marker.Length);
        return body.Length == 0 ? (marker + task).TrimEnd() : Indent(marker + task, body, indent);
    }

    /// <summary>
    /// Gets what goes before a block inside an item: nothing before the first, a line feed before a nested list, and
    /// a blank line before anything else.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <param name="index">Its index in the item.</param>
    /// <returns>The separator.</returns>
    private static string Separator(MarkdownBlock block, int index)
    {
        if (index == 0)
        {
            return string.Empty;
        }

        return block.Kind == MarkdownBlockKind.List ? "\n" : "\n\n";
    }

    /// <summary>
    /// Takes an item's checkbox out of it and writes it as a task box.
    /// </summary>
    /// <param name="item">The <c>li</c> element.</param>
    /// <returns><c>[ ] </c> or <c>[x] </c>, or an empty string when the item has no checkbox of its own.</returns>
    private static string TaskBox(IElement item)
    {
        IElement? box = item.QuerySelectorAll("input[type=checkbox]").FirstOrDefault(box => box.Closest("li") == item);
        if (box is null)
        {
            return string.Empty;
        }

        box.Remove();
        return box.HasAttribute("checked") ? "[x] " : "[ ] ";
    }

    /// <summary>
    /// Puts a prefix before a block's first line and indents the rest, leaving empty lines empty.
    /// </summary>
    /// <param name="first">The prefix of the first line, such as an item's bullet.</param>
    /// <param name="text">The block's text.</param>
    /// <param name="rest">The indent of each further line that has text.</param>
    /// <returns>The prefixed and indented text.</returns>
    private static string Indent(string first, string text, string rest)
    {
        string[] lines = text.Split('\n');
        string[] indented = [.. lines.Select((line, index) => index == 0 ? first + line : Continue(rest, line))];
        return string.Join("\n", indented);
    }

    /// <summary>
    /// Indents one of a block's further lines.
    /// </summary>
    /// <param name="rest">The indent.</param>
    /// <param name="line">The line.</param>
    /// <returns>The line, indented unless it is empty.</returns>
    private static string Continue(string rest, string line)
    {
        return line.Length == 0 ? line : rest + line;
    }

    /// <summary>
    /// Gets an item's bullet or number, with the space after it.
    /// </summary>
    /// <param name="numbered">Whether the list is numbered.</param>
    /// <param name="number">The item's number.</param>
    /// <returns>The marker.</returns>
    private static string Marker(bool numbered, int number)
    {
        return numbered ? number.ToString(CultureInfo.InvariantCulture) + ". " : "- ";
    }

    #endregion Private Methods
}
