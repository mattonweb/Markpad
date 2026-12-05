namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Markdig.Extensions.Emoji;
using Markdig.Extensions.Footnotes;
using Markdig.Extensions.Mathematics;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Maps a block's inlines to Live Preview entries: emphasis, code, links and wikilinks get a style and hidden
/// delimiters; tags get a style; comments and block identifiers are hidden; images, embeds, math, emoji, footnote
/// references and character references become inline widgets (docs/SDD.md section 4.4).
/// </summary>
internal sealed class LivePreviewInlines
{
    #region Private Fields

    /// <summary>
    /// Renders inline widgets.
    /// </summary>
    private readonly LivePreviewWidgets _widgets;

    /// <summary>
    /// Resolves wikilinks, so their style carries the address Read mode's link has.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewInlines"/> class.
    /// </summary>
    /// <param name="widgets">Renders inline widgets.</param>
    /// <param name="resolver">Resolves wikilinks.</param>
    public LivePreviewInlines(LivePreviewWidgets widgets, WikiLinkResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(resolver);
        this._widgets = widgets;
        this._resolver = resolver;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Maps a block's inlines.
    /// </summary>
    /// <param name="container">The block's inlines, or <see langword="null"/> when it has none.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    public IEnumerable<LivePreviewEntry> Map(ContainerInline? container, LivePreviewScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return container is null ? [] : this.MapChildren(container, 1, scope);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Lists a container's inlines.
    /// </summary>
    /// <param name="container">The container.</param>
    /// <returns>Its inlines, in order.</returns>
    private static IEnumerable<Inline> Children(ContainerInline container)
    {
        for (Inline? inline = container.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            yield return inline;
        }
    }

    /// <summary>
    /// Gives the style an emphasis delimiter makes.
    /// </summary>
    /// <param name="delimiter">The delimiter character.</param>
    /// <param name="count">How many of it on each side.</param>
    /// <returns>The style.</returns>
    private static LivePreviewStyleKind KindOf(char delimiter, int count)
    {
        return delimiter switch
        {
            '~' =>
                LivePreviewStyleKind.Strikethrough,
            '=' =>
                LivePreviewStyleKind.Highlight,
            _ =>
                count >= 2 ? LivePreviewStyleKind.Bold : LivePreviewStyleKind.Italic,
        };
    }

    /// <summary>
    /// Maps an inline written between delimiters of the same length on each side, such as <c>**</c> or a backtick.
    /// </summary>
    /// <param name="inline">The inline.</param>
    /// <param name="count">How many delimiter characters on each side.</param>
    /// <param name="kind">The style.</param>
    /// <returns>The style and the two hidden delimiters.</returns>
    private static IEnumerable<LivePreviewEntry> Delimited(Inline inline, int count, LivePreviewStyleKind kind)
    {
        int from = inline.Span.Start;
        int to = inline.Span.End + 1;
        return LivePreviewEntries.Style(from, to, kind)
            .Concat(LivePreviewEntries.Hidden(from, from + count))
            .Concat(LivePreviewEntries.Hidden(to - count, to));
    }

    /// <summary>
    /// Maps an autolink such as <c>&lt;https://example.com&gt;</c>: the address styled, the brackets hidden.
    /// </summary>
    /// <param name="autolink">The autolink.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private static IEnumerable<LivePreviewEntry> Autolink(AutolinkInline autolink, LivePreviewScope scope)
    {
        int from = autolink.Span.Start;
        int to = autolink.Span.End + 1;
        LinkAddress address = scope.Writer.Address(autolink.IsEmail ? "mailto:" + autolink.Url : autolink.Url);
        return LivePreviewEntries.Style(from + 1, to - 1, LivePreviewStyleKind.Link, address)
            .Concat(LivePreviewEntries.Hidden(from, from + 1))
            .Concat(LivePreviewEntries.Hidden(to - 1, to));
    }

    /// <summary>
    /// Hides the backslash before an escaped character.
    /// </summary>
    /// <param name="literal">The escaped character's literal.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The hidden backslash, or nothing when it cannot be found.</returns>
    private static IEnumerable<LivePreviewEntry> Escape(LiteralInline literal, LivePreviewScope scope)
    {
        int from = literal.Span.Start;
        string text = scope.Source.Value;
        if (from < text.Length && text[from] == '\\')
        {
            return LivePreviewEntries.Hidden(from, from + 1);
        }

        return from > 0 && text[from - 1] == '\\' ? LivePreviewEntries.Hidden(from - 1, from) : [];
    }

    /// <summary>
    /// Maps a container's inlines. Like Markdig's renderer, it refuses inlines nested deeper than the pipeline allows,
    /// which also keeps thousands of nested emphasis marks from exhausting the stack.
    /// </summary>
    /// <param name="container">The container.</param>
    /// <param name="depth">How deep the container sits in its block's inlines, from 1.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    /// <exception cref="ArgumentException">The inlines are nested too deeply.</exception>
    private IEnumerable<LivePreviewEntry> MapChildren(ContainerInline container, int depth, LivePreviewScope scope)
    {
        if (depth > scope.Writer.NestingLimit)
        {
            throw new ArgumentException("The inlines are nested too deeply.", nameof(container));
        }

        return Children(container).SelectMany(inline => this.MapInline(inline, depth, scope));
    }

    /// <summary>
    /// Maps one inline.
    /// </summary>
    /// <param name="inline">The inline.</param>
    /// <param name="depth">How deep the inline's container sits.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> MapInline(Inline inline, int depth, LivePreviewScope scope)
    {
        if (inline.Span.IsEmpty)
        {
            return [];
        }

        return inline switch
        {
            EmphasisInline emphasis =>
                Delimited(emphasis, emphasis.DelimiterCount, KindOf(emphasis.DelimiterChar, emphasis.DelimiterCount))
                    .Concat(this.MapChildren(emphasis, depth + 1, scope)),
            CodeInline code =>
                Delimited(code, code.DelimiterCount, LivePreviewStyleKind.InlineCode),
            MathInline or EmojiInline or HtmlEntityInline or FootnoteLink or LinkInline { IsImage: true } =>
                [this.InlineWidget(inline, scope)],
            EmbedInline =>
                [this.InlineWidget(inline, scope)],
            WikiLinkInline wikiLink =>
                this.WikiLink(wikiLink, scope),
            TagInline =>
                LivePreviewEntries.Style(inline.Span.Start, inline.Span.End + 1, LivePreviewStyleKind.Tag),
            CommentInline or BlockReferenceInline =>
                LivePreviewEntries.Hidden(inline.Span.Start, inline.Span.End + 1),
            LinkInline link =>
                this.Link(link, depth, scope),
            AutolinkInline autolink =>
                Autolink(autolink, scope),
            LiteralInline { IsFirstCharacterEscaped: true } literal =>
                Escape(literal, scope),
            ContainerInline container =>
                this.MapChildren(container, depth + 1, scope),
            _ =>
                [],
        };
    }

    /// <summary>
    /// Maps a link: its text styled with its address, the brackets and destination hidden.
    /// </summary>
    /// <param name="link">The link.</param>
    /// <param name="depth">How deep the link's container sits.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> Link(LinkInline link, int depth, LivePreviewScope scope)
    {
        LinkAddress address = scope.Writer.Address(link.GetDynamicUrl?.Invoke() ?? link.Url ?? string.Empty);
        int from = link.Span.Start;
        int to = link.Span.End + 1;
        if (link.IsAutoLink || link.FirstChild is null || link.LastChild is null)
        {
            return LivePreviewEntries.Style(from, to, LivePreviewStyleKind.Link, address);
        }

        int labelFrom = link.FirstChild.Span.Start;
        int labelTo = link.LastChild.Span.End + 1;
        return LivePreviewEntries.Style(labelFrom, labelTo, LivePreviewStyleKind.Link, address)
            .Concat(LivePreviewEntries.Hidden(from, labelFrom))
            .Concat(LivePreviewEntries.Hidden(labelTo, to))
            .Concat(this.MapChildren(link, depth + 1, scope));
    }

    /// <summary>
    /// Maps a wikilink: the text it shows styled with its address, the brackets, target and bar around it hidden.
    /// </summary>
    /// <param name="link">The wikilink.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The entries.</returns>
    private IEnumerable<LivePreviewEntry> WikiLink(WikiLinkInline link, LivePreviewScope scope)
    {
        WikiResolution resolution = this._resolver.Resolve(link.Target, scope.Links);
        LinkAddress address = scope.Writer.Address(resolution.Href);
        LivePreviewStyleKind kind = resolution.Path is null
            ? LivePreviewStyleKind.UnresolvedLink
            : LivePreviewStyleKind.WikiLink;
        int textFrom = link.TextSpan.Start;
        int textTo = link.TextSpan.End + 1;
        return LivePreviewEntries.Hidden(link.Span.Start, textFrom)
            .Concat(LivePreviewEntries.Style(textFrom, textTo, kind, address))
            .Concat(LivePreviewEntries.Hidden(textTo, link.Span.End + 1));
    }

    /// <summary>
    /// Renders an inline as a widget in its line.
    /// </summary>
    /// <param name="inline">The inline.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    private LivePreviewWidget InlineWidget(Inline inline, LivePreviewScope scope)
    {
        SourceRange range = LivePreviewEntries.Range(inline.Span.Start, inline.Span.End + 1);
        return this._widgets.Render(inline, range, WidgetPlacement.Inline, scope);
    }

    #endregion
}
