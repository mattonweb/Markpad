namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Markdig.Extensions.Mathematics;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Maps the blocks that overlap the covered range to Live Preview entries: headings, quotes, callouts and list
/// markers get styles and hidden syntax; comments are hidden; tables, math, diagrams, code, rules, raw HTML, front
/// matter and note embeds become block widgets (docs/SDD.md section 4.4, PRD LIVE-2 and LIVE-3).
/// </summary>
internal sealed class LivePreviewBlocks
{
    #region Private Fields

    /// <summary>
    /// The HTML elements that have no closing tag.
    /// </summary>
    private static readonly FrozenSet<string> VoidElements = new[] { "br", "hr", "img", "input", "wbr" }
        .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Maps each block's inlines.
    /// </summary>
    private readonly LivePreviewInlines _inlines;

    /// <summary>
    /// Renders block widgets.
    /// </summary>
    private readonly LivePreviewWidgets _widgets;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewBlocks"/> class.
    /// </summary>
    /// <param name="inlines">Maps each block's inlines.</param>
    /// <param name="widgets">Renders block widgets.</param>
    public LivePreviewBlocks(LivePreviewInlines inlines, LivePreviewWidgets widgets)
    {
        ArgumentNullException.ThrowIfNull(inlines);
        ArgumentNullException.ThrowIfNull(widgets);
        this._inlines = inlines;
        this._widgets = widgets;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Maps a container's blocks that overlap the covered range.
    /// </summary>
    /// <param name="container">The document, or a block that holds blocks.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    public IEnumerable<LivePreviewEntry> Map(ContainerBlock container, LivePreviewScope scope)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(scope);
        return container
            .Where(block => !block.Span.IsEmpty && Overlaps(block.Span, scope.Covered))
            .SelectMany(block => this.MapBlock(block, scope));
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether a block's text overlaps a range.
    /// </summary>
    /// <param name="span">The block's text.</param>
    /// <param name="range">The range.</param>
    /// <returns>Whether they overlap.</returns>
    private static bool Overlaps(SourceSpan span, SourceRange range)
    {
        return span.Start < range.To.Value && span.End + 1 > range.From.Value;
    }

    /// <summary>
    /// Finds the start of the line holding an offset.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The offset of the line's first character.</returns>
    private static int LineStart(string text, int position)
    {
        return position == 0 ? 0 : text.LastIndexOf('\n', position - 1) + 1;
    }

    /// <summary>
    /// Finds where a block's text ends. A fence with no closing fence runs to the end of the text, or of the quote or
    /// list item it is in, but Markdig ends its span one character past its opening fence's markers; so its end is
    /// that of its last line, or of its opening line when it has no other.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <param name="text">The text.</param>
    /// <returns>The offset just past the block's last character.</returns>
    private static int BlockEnd(Block block, string text)
    {
        if (block is not LeafBlock leaf || block is not IFencedBlock fence || fence.ClosingFencedCharCount > 0)
        {
            return block.Span.End + 1;
        }

        int lastLine = leaf.Lines.Count == 0 ? -1 : leaf.Lines.Lines[leaf.Lines.Count - 1].Slice.End;
        return Math.Max(LineEnd(text, block.Span.Start), lastLine + 1);
    }

    /// <summary>
    /// Finds the end of the line holding an offset.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The offset of the line feed that ends the line, or the text's length.</returns>
    private static int LineEnd(string text, int position)
    {
        int newline = text.IndexOf('\n', position);
        return newline < 0 ? text.Length : newline;
    }

    /// <summary>
    /// Gives the style of a heading level.
    /// </summary>
    /// <param name="level">The level, 1 to 6.</param>
    /// <returns>The style.</returns>
    private static LivePreviewStyleKind HeadingKind(int level)
    {
        return LivePreviewStyleKind.Heading1 + (Math.Clamp(level, 1, 6) - 1);
    }

    /// <summary>
    /// Lists the start of every line in a range.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">Where the range starts.</param>
    /// <param name="to">Where it ends, not included.</param>
    /// <returns>Each line's first offset.</returns>
    private static IEnumerable<int> LineStarts(string text, int from, int to)
    {
        for (int line = LineStart(text, from); line < to; line = LineEnd(text, line) + 1)
        {
            yield return line;
        }
    }

    /// <summary>
    /// Hides a quote line's <c>&gt;</c> marker and the space after it, past the markers of the quotes around it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="line">Where to look: the line's first offset, or the quote's own marker on its first line.</param>
    /// <param name="depth">How many quote markers come before this quote's on the line.</param>
    /// <returns>The hidden marker, or nothing when the line has none, as a lazy continuation line does not.</returns>
    private static IEnumerable<LivePreviewEntry> QuoteMarker(string text, int line, int depth)
    {
        int marker = line;
        for (int outer = 0; outer < depth && marker >= 0; outer++)
        {
            marker = AfterQuoteMarker(text, marker);
        }

        int after = marker < 0 ? -1 : AfterQuoteMarker(text, marker);
        return after < 0 ? [] : LivePreviewEntries.Hidden(text.IndexOf('>', marker), after);
    }

    /// <summary>
    /// Finds where a quote marker ends: past the spaces before it, the <c>&gt;</c>, and one space after it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">Where to look.</param>
    /// <returns>The offset after the marker, or -1 when the line has no marker there.</returns>
    private static int AfterQuoteMarker(string text, int from)
    {
        int end = LineEnd(text, from);
        int marker = from;
        while (marker < end && text[marker] == ' ')
        {
            marker++;
        }

        if (marker >= end || text[marker] != '>')
        {
            return -1;
        }

        return marker + 1 < end && text[marker + 1] == ' ' ? marker + 2 : marker + 1;
    }

    /// <summary>
    /// Counts the quotes around a block.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <returns>How many of its ancestors are quotes.</returns>
    private static int QuoteDepth(Block block)
    {
        int depth = 0;
        for (Block? parent = block.Parent; parent is not null; parent = parent.Parent)
        {
            depth += parent is QuoteBlock ? 1 : 0;
        }

        return depth;
    }

    /// <summary>
    /// Finds where a list item's number ends, after its <c>.</c> or <c>)</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">Where the number starts.</param>
    /// <returns>The offset just after the delimiter.</returns>
    private static int NumberEnd(string text, int from)
    {
        int end = from;
        while (end < text.Length && char.IsAsciiDigit(text[end]))
        {
            end++;
        }

        return end < text.Length && text[end] is '.' or ')' ? end + 1 : end;
    }

    /// <summary>
    /// Tells whether a raw HTML block holds whole elements, so it can be drawn on its own. A block that only opens an
    /// element, as <c>&lt;details&gt;</c> does around Markdown, stays as source; drawn alone it would be empty.
    /// </summary>
    /// <param name="block">The HTML block.</param>
    /// <param name="text">The document's text.</param>
    /// <returns>Whether the block is whole: a comment, a void element, or an element closed at the block's end.</returns>
    private static bool IsWhole(HtmlBlock block, string text)
    {
        if (block.Type == HtmlBlockType.Comment)
        {
            return true;
        }

        string html = text.Substring(block.Span.Start, block.Span.Length).Trim();
        int nameEnd = 1;
        while (nameEnd < html.Length && (char.IsAsciiLetterOrDigit(html[nameEnd]) || html[nameEnd] == '-'))
        {
            nameEnd++;
        }

        string name = html.Substring(1, nameEnd - 1);
        if (name.Length == 0 || !char.IsAsciiLetter(name[0]))
        {
            return false;
        }

        return VoidElements.Contains(name) || html.EndsWith("</" + name + ">", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Maps one block.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> MapBlock(Block block, LivePreviewScope scope)
    {
        return block switch
        {
            CodeBlock frontMatter when FrontMatterBlocks.Is(frontMatter) =>
                [this.FrontMatter(frontMatter, scope)],
            HeadingBlock heading =>
                this.Heading(heading, scope),
            ParagraphBlock paragraph =>
                this._inlines.Map(paragraph.Inline, scope),
            Table or MathBlock or CodeBlock or ThematicBreakBlock or NoteEmbedBlock =>
                [this.BlockWidget(block, scope)],
            HtmlBlock html when IsWhole(html, scope.Source.Value) =>
                [this.BlockWidget(block, scope)],
            CommentBlock comment =>
                LivePreviewEntries.Hidden(comment.Span.Start, comment.Span.End + 1),
            CalloutBlock callout =>
                this.Callout(callout, scope),
            QuoteBlock quote =>
                this.Quote(quote, null, scope),
            ListItemBlock item =>
                this.Item(item, scope),
            ContainerBlock container =>
                this.Map(container, scope),
            _ =>
                [],
        };
    }

    /// <summary>
    /// Renders a block as a widget. A block alone on its lines replaces them whole; one that shares its first line
    /// with a list marker sits in the line instead.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    private LivePreviewWidget BlockWidget(Block block, LivePreviewScope scope)
    {
        string text = scope.Source.Value;
        int start = block.Span.Start;
        int lineStart = LineStart(text, start);
        bool alone = text.AsSpan(lineStart, start - lineStart).IsWhiteSpace();
        SourceRange range = LivePreviewEntries.Range(alone ? lineStart : start, BlockEnd(block, text));
        return this._widgets.Render(block, range, alone ? WidgetPlacement.Block : WidgetPlacement.Inline, scope);
    }

    /// <summary>
    /// Renders front matter as the properties table Read mode shows, with where each property is written.
    /// </summary>
    /// <param name="frontMatter">The front matter.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    private LivePreviewWidget FrontMatter(CodeBlock frontMatter, LivePreviewScope scope)
    {
        SourceRange range = LivePreviewEntries.Range(frontMatter.Span.Start, frontMatter.Span.End + 1);
        string html = PropertiesSectionWriter.WritePlaced(frontMatter).Html.Value;
        return this._widgets.Compose(html, range, WidgetPlacement.Block, scope);
    }

    /// <summary>
    /// Maps a heading: the whole heading styled, its <c>#</c> marker or setext underline hidden.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> Heading(HeadingBlock heading, LivePreviewScope scope)
    {
        string text = scope.Source.Value;
        int from = heading.Span.Start;
        int to = heading.Span.End + 1;
        IEnumerable<LivePreviewEntry> marker = heading.IsSetext
            ? LivePreviewEntries.Hidden(LineStart(text, heading.Span.End), to)
            : LivePreviewEntries.Hidden(from, heading.Inline?.FirstChild?.Span.Start ?? from);
        return LivePreviewEntries.Style(from, heading.IsSetext ? LineEnd(text, from) : to, HeadingKind(heading.Level))
            .Concat(marker)
            .Concat(this._inlines.Map(heading.Inline, scope));
    }

    /// <summary>
    /// Maps a quote: every line styled, each line's marker hidden, and the blocks inside it mapped.
    /// </summary>
    /// <param name="quote">The quote.</param>
    /// <param name="callout">The callout's kind, or <see langword="null"/> for a plain quote.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> Quote(QuoteBlock quote, CalloutKind? callout, LivePreviewScope scope)
    {
        string text = scope.Source.Value;
        int from = quote.Span.Start;
        int to = quote.Span.End + 1;
        IEnumerable<LivePreviewEntry> style = callout is { } kind
            ? LivePreviewEntries.Callout(from, to, kind)
            : LivePreviewEntries.Style(from, to, LivePreviewStyleKind.Quote);
        int depth = QuoteDepth(quote);
        return style
            .Concat(LineStarts(text, from, to).SelectMany(line =>
                line <= from ? QuoteMarker(text, from, 0) : QuoteMarker(text, line, depth)))
            .Concat(this.Map(quote, scope));
    }

    /// <summary>
    /// Maps a callout like a quote in its kind's colors. Its <c>[!tip]</c> marker is drawn as the default title, or,
    /// when the callout has a title of its own, hidden with the space after it while the title is styled.
    /// </summary>
    /// <param name="callout">The callout.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> Callout(CalloutBlock callout, LivePreviewScope scope)
    {
        IEnumerable<LivePreviewEntry> quote = this.Quote(callout, callout.Kind, scope);
        int markerFrom = callout.MarkerSpan.Start;
        int markerTo = callout.MarkerSpan.End + 1;
        if (callout.Title is { } title && title.FirstChild is { } first && title.LastChild is { } last)
        {
            int titleFrom = first.Span.Start;
            int titleTo = last.Span.End + 1;
            return quote
                .Concat(LivePreviewEntries.Hidden(markerFrom, titleFrom))
                .Concat(LivePreviewEntries.Style(titleFrom, titleTo, LivePreviewStyleKind.CalloutTitle))
                .Concat(this._inlines.Map(title, scope));
        }

        string html = "<span class=\"markdown-alert-title\">" + WebUtility.HtmlEncode(AlertTitles.Of(callout.Written)) +
            "</span>";
        SourceRange range = LivePreviewEntries.Range(markerFrom, markerTo);
        return quote.Append(this._widgets.Compose(html, range, WidgetPlacement.Inline, scope));
    }

    /// <summary>
    /// Maps a list item: a task's box becomes a checkbox, a bullet becomes a dot, a number is styled; then the
    /// blocks inside the item are mapped.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> Item(ListItemBlock item, LivePreviewScope scope)
    {
        int start = item.Span.Start;
        TaskList? task = (item.Count > 0 ? item[0] as ParagraphBlock : null)?.Inline?.FirstChild as TaskList;
        IEnumerable<LivePreviewEntry> marker;
        if (task is not null)
        {
            LivePreviewTask box = new LivePreviewTask
            {
                Range = LivePreviewEntries.Range(task.Span.Start, task.Span.End + 1),
                IsChecked = task.Checked,
            };
            marker = LivePreviewEntries.Hidden(start, task.Span.Start).Append(box);
        }
        else if (item.Parent is ListBlock { IsOrdered: true })
        {
            marker = LivePreviewEntries.Style(start, NumberEnd(scope.Source.Value, start), LivePreviewStyleKind.ListNumber);
        }
        else
        {
            marker = [new LivePreviewBullet { Range = LivePreviewEntries.Range(start, start + 1) }];
        }

        return marker.Concat(this.Map(item, scope));
    }

    #endregion
}
