namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Concurrent;
using System.Linq;
using Markdig.Extensions.Footnotes;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Renders Live Preview widgets: Markdig writes a node's HTML with the same pipeline as Read mode, and the same
/// composer gives its images addresses and sanitizes it (PRD LIVE-6). Widgets without images are cached by their
/// source text, so a table or a diagram that did not change is not written or sanitized again on the next map. A
/// widget whose HTML depends on more than its own text, such as a footnote reference's number or an embed, which
/// shows another file, is not cached.
/// </summary>
internal sealed class LivePreviewWidgets
{
    #region Private Fields

    /// <summary>
    /// How many widgets the cache holds before it starts again.
    /// </summary>
    private const int CacheLimit = 4096;

    /// <summary>
    /// What the cache key of a widget rendered from its source starts with.
    /// </summary>
    private const string SourceKey = "source|";

    /// <summary>
    /// What the cache key of a widget made from ready HTML starts with.
    /// </summary>
    private const string HtmlKey = "html|";

    /// <summary>
    /// Gives images addresses and sanitizes, as for Read mode.
    /// </summary>
    private readonly HtmlBodyComposer _composer;

    /// <summary>
    /// The sanitized HTML and links of each widget without images, by its source text or by the HTML it was made
    /// from.
    /// </summary>
    private readonly ConcurrentDictionary<string, RenderedBody> _cache =
        new ConcurrentDictionary<string, RenderedBody>(StringComparer.Ordinal);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewWidgets"/> class.
    /// </summary>
    /// <param name="composer">Gives images addresses and sanitizes, as for Read mode.</param>
    public LivePreviewWidgets(HtmlBodyComposer composer)
    {
        ArgumentNullException.ThrowIfNull(composer);
        this._composer = composer;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Renders a syntax-tree node as a widget.
    /// </summary>
    /// <param name="node">The block or inline the widget shows.</param>
    /// <param name="range">The text the widget replaces.</param>
    /// <param name="placement">How the widget sits in the text.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    public LivePreviewWidget Render(
        MarkdownObject node,
        SourceRange range,
        WidgetPlacement placement,
        LivePreviewScope scope)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(scope);
        if (node is FootnoteLink or EmbedInline or NoteEmbedBlock)
        {
            return this.Make(scope.Writer.Html(node), null, range, placement, scope);
        }

        // Keyed by the text the widget replaces, not the node's span, which Markdig cuts short for a fence that is never
        // closed: two such fences would otherwise share one widget.
        string key = SourceKey + scope.Source.Value[range.From.Value..range.To.Value];
        if (this._cache.TryGetValue(key, out RenderedBody? cached))
        {
            return WidgetOf(cached, range, placement);
        }

        return this.Make(scope.Writer.Html(node), key, range, placement, scope);
    }

    /// <summary>
    /// Makes a widget from HTML that has not been sanitized yet.
    /// </summary>
    /// <param name="html">The HTML.</param>
    /// <param name="range">The text the widget replaces.</param>
    /// <param name="placement">How the widget sits in the text.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    public LivePreviewWidget Compose(string html, SourceRange range, WidgetPlacement placement, LivePreviewScope scope)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(scope);
        string key = HtmlKey + html;
        if (this._cache.TryGetValue(key, out RenderedBody? cached))
        {
            return WidgetOf(cached, range, placement);
        }

        return this.Make(html, key, range, placement, scope);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes a widget from a rendered body.
    /// </summary>
    /// <param name="body">The sanitized HTML, with its images and links.</param>
    /// <param name="range">The text the widget replaces.</param>
    /// <param name="placement">How the widget sits in the text.</param>
    /// <returns>The widget.</returns>
    private static LivePreviewWidget WidgetOf(RenderedBody body, SourceRange range, WidgetPlacement placement)
    {
        return new LivePreviewWidget
        {
            Range = range,
            Html = body.Html,
            Placement = placement,
            Images = body.Images,
            Links = body.Links.Select(static link => link.Address).ToArray(),
        };
    }

    /// <summary>
    /// Sanitizes a widget's HTML and caches it when it shows no images.
    /// </summary>
    /// <param name="html">The HTML Markdig wrote.</param>
    /// <param name="key">The widget's cache key, or <see langword="null"/> for a widget that is never cached.</param>
    /// <param name="range">The text the widget replaces.</param>
    /// <param name="placement">How the widget sits in the text.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The widget.</returns>
    private LivePreviewWidget Make(
        string html,
        string? key,
        SourceRange range,
        WidgetPlacement placement,
        LivePreviewScope scope)
    {
        RenderedBody body = this._composer.Compose(html, scope.Location, scope.Options);
        if (key is not null && body.Images.Length == 0)
        {
            this.Remember(key, body);
        }

        return WidgetOf(body, range, placement);
    }

    /// <summary>
    /// Caches a widget's sanitized HTML, starting the cache again when it is full.
    /// </summary>
    /// <param name="key">The widget's cache key.</param>
    /// <param name="sanitized">The sanitized HTML, with its links.</param>
    private void Remember(string key, RenderedBody sanitized)
    {
        if (this._cache.Count >= CacheLimit)
        {
            this._cache.Clear();
        }

        this._cache[key] = sanitized;
    }

    #endregion
}
