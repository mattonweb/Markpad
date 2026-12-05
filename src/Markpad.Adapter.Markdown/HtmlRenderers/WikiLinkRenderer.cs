namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// Writes a wikilink as <c>&lt;a class="wikilink" href="…" data-target="…"&gt;</c>, with the class
/// <c>unresolved</c> added when its target was not found (PRD OBS-1). The address is the file's path from the shown
/// document's folder, so the host follows it like any other link.
/// </summary>
internal sealed class WikiLinkRenderer : HtmlObjectRenderer<WikiLinkInline>
{
    #region Private Fields

    /// <summary>
    /// Resolves the link's target.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WikiLinkRenderer"/> class.
    /// </summary>
    /// <param name="resolver">Resolves the link's target.</param>
    public WikiLinkRenderer(WikiLinkResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        this._resolver = resolver;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes a link to what a wikilink or an embed resolved to.
    /// </summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="resolution">What the target resolved to.</param>
    /// <param name="target">What the link names.</param>
    public static void WriteLink(HtmlRenderer renderer, WikiResolution resolution, WikiTarget target)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(resolution);
        ArgumentNullException.ThrowIfNull(target);
        string text = target.Label ?? target.Written;
        if (!renderer.EnableHtmlForInline)
        {
            renderer.WriteEscape(text);
            return;
        }

        renderer.Write(resolution.Path is null
            ? "<a class=\"wikilink unresolved\" href=\""
            : "<a class=\"wikilink\" href=\"");
        renderer.WriteEscapeUrl(resolution.Href);
        renderer.Write("\" data-target=\"").WriteEscape(target.Written).Write("\">");
        renderer.WriteEscape(text).Write("</a>");
    }

    #endregion

    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, WikiLinkInline obj)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(obj);
        WikiResolution resolution = this._resolver.Resolve(obj.Target, ObsidianHtmlRenderer.ScopeOf(renderer));
        WriteLink(renderer, resolution, obj.Target);
    }

    #endregion
}
