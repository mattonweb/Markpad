namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Writes a tag as <c>&lt;span class="tag"&gt;#tag&lt;/span&gt;</c> (PRD OBS-8).
/// </summary>
internal sealed class TagRenderer : HtmlObjectRenderer<TagInline>
{
    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, TagInline obj)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(obj);
        if (!renderer.EnableHtmlForInline)
        {
            renderer.WriteEscape(obj.Text);
            return;
        }

        renderer.Write("<span class=\"tag\">").WriteEscape(obj.Text).Write("</span>");
    }

    #endregion
}
