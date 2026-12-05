namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.Parsers;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// Writes a callout with GitHub's alert classes, so GitHub's styles draw the five kinds it has and Markpad's draw the
/// rest (PRD OBS-4): a <c>div</c> with its title in a paragraph, or, when it folds, <c>details</c> with its title in
/// <c>summary</c>, open when written with <c>+</c>.
/// </summary>
internal sealed class CalloutRenderer : HtmlObjectRenderer<CalloutBlock>
{
    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, CalloutBlock obj)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(obj);
        bool folds = obj.Fold != CalloutFold.None;
        string element = folds ? "details" : "div";
        string titleElement = folds ? "summary" : "p";
        renderer.EnsureLine();
        renderer.Write('<').Write(element).Write(" class=\"markdown-alert markdown-alert-")
            .Write(obj.Kind.ToString().ToLowerInvariant()).Write('"').WriteAttributes(obj);
        renderer.WriteLine(obj.Fold == CalloutFold.Expanded ? " open>" : ">");
        renderer.Write('<').Write(titleElement).Write(" class=\"markdown-alert-title\">");
        if (obj.Title is { } title)
        {
            renderer.WriteChildren(title);
        }
        else
        {
            renderer.WriteEscape(AlertTitles.Of(obj.Written));
        }

        renderer.Write("</").Write(titleElement).WriteLine(">");
        renderer.WriteChildren(obj);
        renderer.EnsureLine();
        renderer.Write("</").Write(element).WriteLine(">");
    }

    #endregion
}
