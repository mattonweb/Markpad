namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using System.IO;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// Writes an embed inside a paragraph: an image as <c>&lt;img&gt;</c>, with the width, or width and height, its label
/// gives (PRD OBS-3); anything else as a link. An image the vault does not have keeps the name as written, so the
/// image rewriter shows its placeholder (PRD IMG-4).
/// </summary>
internal sealed class EmbedRenderer : HtmlObjectRenderer<EmbedInline>
{
    #region Private Fields

    /// <summary>
    /// Resolves the embed's target.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="EmbedRenderer"/> class.
    /// </summary>
    /// <param name="resolver">Resolves the embed's target.</param>
    public EmbedRenderer(WikiLinkResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        this._resolver = resolver;
    }

    #endregion

    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, EmbedInline obj)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(obj);
        LinkScope scope = ObsidianHtmlRenderer.ScopeOf(renderer);
        if (!obj.IsImage)
        {
            WikiLinkRenderer.WriteLink(renderer, this._resolver.Resolve(obj.Target, scope), obj.Target);
            return;
        }

        WikiTarget picture = new WikiTarget { Written = obj.Target.Written, Path = obj.Target.Path };
        WikiResolution resolution = this._resolver.Resolve(picture, scope);
        string? label = obj.Target.Label;
        string[] size = label?.Split('x') ?? [];
        bool sized = size.Length is 1 or 2 && Array.TrueForAll(size, IsNumber);
        string alt = sized || string.IsNullOrEmpty(label) ? Path.GetFileName(obj.Target.Path) : label;
        if (!renderer.EnableHtmlForInline)
        {
            renderer.WriteEscape(alt);
            return;
        }

        renderer.Write("<img src=\"").WriteEscapeUrl(resolution.Href).Write("\" alt=\"").WriteEscape(alt).Write('"');
        if (sized)
        {
            renderer.Write(" width=\"").Write(size[0]).Write('"');
        }

        if (sized && size.Length == 2)
        {
            renderer.Write(" height=\"").Write(size[1]).Write('"');
        }

        renderer.Write(" />");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether text is a whole number of pixels.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it is one to five digits.</returns>
    private static bool IsNumber(string text)
    {
        return text.Length is > 0 and <= 5 && text.AsSpan().IndexOfAnyExceptInRange('0', '9') < 0;
    }

    #endregion
}
