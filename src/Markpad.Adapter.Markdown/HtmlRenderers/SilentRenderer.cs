namespace Markpad.Adapter.Markdown.HtmlRenderers;

using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

/// <summary>
/// Writes nothing for a node: comments (PRD OBS-6) and block identifiers (PRD OBS-9).
/// </summary>
/// <typeparam name="T">The node's type.</typeparam>
internal sealed class SilentRenderer<T> : HtmlObjectRenderer<T>
    where T : MarkdownObject
{
    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, T obj)
    {
        // Nothing is shown.
    }

    #endregion
}
