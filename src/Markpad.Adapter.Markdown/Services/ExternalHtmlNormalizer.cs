// Ported from Quill's normalizeExternalHTML normalizers (packages/quill/src/modules/normalizeExternalHTML in
// https://github.com/slab/quill), and changed: Word's list paragraphs become nested lists rather than Quill's indent
// classes. Quill's license, which this file's source and every build carry (Licenses/quill.txt):
//
// Copyright (c) 2017-2024, Slab
// Copyright (c) 2014, Jason Chen
// Copyright (c) 2013, salesforce.com
// All rights reserved.
//
// Redistribution and use in source and binary forms, with or without modification, are permitted provided that the
// following conditions are met:
//
// 1. Redistributions of source code must retain the above copyright notice, this list of conditions and the
//    following disclaimer.
//
// 2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the
//    following disclaimer in the documentation and/or other materials provided with the distribution.
//
// 3. Neither the name of the copyright holder nor the names of its contributors may be used to endorse or promote
//    products derived from this software without specific prior written permission.
//
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES,
// INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
// DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
// SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
// SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY,
// WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE
// USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Undoes the ways Word and Google Docs write HTML that does not say what it means, before the HTML is read as
/// Markdown: Word writes a list as paragraphs with list styles, and Google Docs wraps a whole copy in a bold element
/// whose style says it is not bold.
/// </summary>
internal static partial class ExternalHtmlNormalizer
{
    #region Public Methods

    /// <summary>
    /// Rewrites a pasted document in place, if Word or Google Docs wrote it.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    public static void Normalize(IDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        IElement root = document.DocumentElement;
        if (root.GetAttribute("xmlns:w") == "urn:schemas-microsoft-com:office:word")
        {
            NormalizeWordLists(document);
        }

        if (document.QuerySelector("[id^=\"docs-internal-guid-\"]") is not null)
        {
            UnwrapNormalWeight(document);
            RemoveEmptyLines(document);
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Finds Word's list number format for one level of one list, in the document's style sheet.
    /// </summary>
    /// <returns>The expression; its pattern is built per list, so it is not generated.</returns>
    /// <param name="list">The list's number in Word's styles.</param>
    /// <param name="level">The level, from 1.</param>
    private static Regex ListFormat(int list, int level)
    {
        string pattern = string.Create(
            CultureInfo.InvariantCulture,
            $@"@list l{list}:level{level}\s*\{{[^\}}]*mso-level-number-format:\s*([\w-]+)");
        return new Regex(pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
    }

    /// <summary>
    /// Matches the marker Word puts inside each list paragraph, styled to be ignored.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"\bmso-list:[^;]*ignore", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex IgnoredMarker();

    /// <summary>
    /// Matches a list paragraph's list number, as in <c>mso-list: l0 level1</c>.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"\bmso-list:[^;]*\bl(\d+)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex ListNumber();

    /// <summary>
    /// Matches a list paragraph's level, from 1, as in <c>mso-list: l0 level1</c>.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"\bmso-list:[^;]*\blevel(\d+)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex ListLevel();

    /// <summary>
    /// Matches a style that sets normal weight.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(@"font-weight:\s*normal", RegexOptions.None, 1000)]
    private static partial Regex NormalWeight();

    /// <summary>
    /// Turns Word's list paragraphs into lists, one list for each run of paragraphs from the same Word list.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    private static void NormalizeWordLists(IDocument document)
    {
        IElement[] styled = [.. document.QuerySelectorAll("[style*=mso-list]")];
        foreach (IElement marker in styled.Where(static element => IgnoredMarker().IsMatch(Style(element))))
        {
            marker.Remove();
        }

        string html = document.DocumentElement.InnerHtml;
        WordListItem[] found = [.. styled.Select(element => ReadWordItem(element, html)).OfType<WordListItem>()];
        Queue<WordListItem> items = new Queue<WordListItem>(found);
        while (items.Count > 0)
        {
            ReplaceWithList(document, TakeRun(items));
        }
    }

    /// <summary>
    /// Reads one of Word's list paragraphs.
    /// </summary>
    /// <param name="element">The paragraph.</param>
    /// <param name="html">The whole document, whose style sheet says whether the list is bulleted.</param>
    /// <returns>The item, or <see langword="null"/> when the paragraph names no list, or was a marker.</returns>
    private static WordListItem? ReadWordItem(IElement element, string html)
    {
        Match number = ListNumber().Match(Style(element));
        if (!number.Success || element.ParentElement is null)
        {
            return null;
        }

        int list = int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture);
        Match levelMatch = ListLevel().Match(Style(element));
        int level = levelMatch.Success ? int.Parse(levelMatch.Groups[1].Value, CultureInfo.InvariantCulture) : 1;
        Match format = ListFormat(list, level).Match(html);
        bool bulleted = format.Success && format.Groups[1].Value == "bullet";
        return new WordListItem { Element = element, List = list, Level = level, Bulleted = bulleted };
    }

    /// <summary>
    /// Takes the next run of items that follow one another in the document and belong to the same Word list.
    /// </summary>
    /// <param name="items">The items still to place, in document order.</param>
    /// <returns>The run.</returns>
    private static List<WordListItem> TakeRun(Queue<WordListItem> items)
    {
        List<WordListItem> run = [items.Dequeue()];
        while (items.Count > 0 && FollowsInList(run[^1], items.Peek()))
        {
            run.Add(items.Dequeue());
        }

        return run;
    }

    /// <summary>
    /// Tells whether an item continues the run another item ends.
    /// </summary>
    /// <param name="last">The run's last item.</param>
    /// <param name="next">The next item.</param>
    /// <returns>Whether it is the next element and from the same Word list.</returns>
    private static bool FollowsInList(WordListItem last, WordListItem next)
    {
        return next.List == last.List && next.Element == last.Element.NextElementSibling;
    }

    /// <summary>
    /// Replaces a run of list paragraphs with one list, nested where the paragraphs' levels go deeper.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    /// <param name="run">The run.</param>
    private static void ReplaceWithList(IDocument document, List<WordListItem> run)
    {
        Stack<(IElement List, int Level)> open = new Stack<(IElement List, int Level)>();
        IElement root = NewList(document, run[0]);
        open.Push((root, run[0].Level));
        foreach (WordListItem item in run)
        {
            IElement list = ListFor(document, open, item);
            IElement entry = document.CreateElement("li");
            entry.InnerHtml = item.Element.InnerHtml;
            list.AppendChild(entry);
        }

        run[0].Element.ReplaceWith(root);
        foreach (WordListItem item in run.Skip(1))
        {
            item.Element.Remove();
        }
    }

    /// <summary>
    /// Finds the list an item belongs in: a shallower open list, or a new list nested in the deepest one's last item.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    /// <param name="open">The lists open so far, deepest on top.</param>
    /// <param name="item">The item.</param>
    /// <returns>The list to append the item to.</returns>
    private static IElement ListFor(IDocument document, Stack<(IElement List, int Level)> open, WordListItem item)
    {
        while (open.Count > 1 && open.Peek().Level > item.Level)
        {
            open.Pop();
        }

        (IElement current, int level) = open.Peek();
        if (item.Level <= level)
        {
            return current;
        }

        IElement nested = NewList(document, item);
        IElement parent = current.LastElementChild ?? current;
        parent.AppendChild(nested);
        open.Push((nested, item.Level));
        return nested;
    }

    /// <summary>
    /// Creates a list of an item's kind.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    /// <param name="item">The item.</param>
    /// <returns>A <c>ul</c> for a bulleted item, otherwise an <c>ol</c>.</returns>
    private static IElement NewList(IDocument document, WordListItem item)
    {
        return document.CreateElement(item.Bulleted ? "ul" : "ol");
    }

    /// <summary>
    /// Replaces each bold element whose style says normal weight with its content, as Google Docs wraps a copy in one.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    private static void UnwrapNormalWeight(IDocument document)
    {
        IElement[] wrappers = [.. document.QuerySelectorAll("b[style*=\"font-weight\"]")];
        foreach (IElement wrapper in wrappers.Where(static element => NormalWeight().IsMatch(Style(element))))
        {
            wrapper.ReplaceWith([.. wrapper.ChildNodes]);
        }
    }

    /// <summary>
    /// Removes the line breaks Google Docs puts between paragraphs and lists, which only stand for the gap between
    /// them.
    /// </summary>
    /// <param name="document">The pasted document.</param>
    private static void RemoveEmptyLines(IDocument document)
    {
        IElement[] breaks = [.. document.QuerySelectorAll("br")];
        foreach (IElement lineBreak in breaks.Where(static element => BetweenBlocks(element)))
        {
            lineBreak.Remove();
        }
    }

    /// <summary>
    /// Tells whether an element sits between two paragraphs or lists.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether both its neighbors are a <c>p</c>, <c>ol</c> or <c>ul</c>.</returns>
    private static bool BetweenBlocks(IElement element)
    {
        return IsBlock(element.PreviousElementSibling) && IsBlock(element.NextElementSibling);
    }

    /// <summary>
    /// Tells whether an element is a paragraph or a list.
    /// </summary>
    /// <param name="element">The element, if there is one.</param>
    /// <returns>Whether it is a <c>p</c>, <c>ol</c> or <c>ul</c>.</returns>
    private static bool IsBlock(IElement? element)
    {
        return element?.LocalName is "p" or "ol" or "ul";
    }

    /// <summary>
    /// Gets an element's style attribute.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The style, or an empty string.</returns>
    private static string Style(IElement element)
    {
        return element.GetAttribute("style") ?? string.Empty;
    }

    #endregion Private Methods
}
