namespace Markpad.Adapter.Markdown.Services;

using System;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.HtmlRenderers;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Adds TOML front matter between <c>+++</c> lines to the pipeline, as Markdig's own extension adds YAML front matter
/// between <c>---</c> lines. Neither is rendered in place: the properties table shows both (PRD GFM-8).
/// </summary>
internal sealed class TomlFrontMatterExtension : IMarkdownExtension
{
    #region Public Methods

    /// <inheritdoc/>
    public void Setup(MarkdownPipelineBuilder pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);

        // First, so a list item's '+' never sees the fence.
        pipeline.BlockParsers.Insert(0, new TomlFrontMatterParser());
    }

    /// <inheritdoc/>
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        if (renderer is HtmlRenderer html)
        {
            // Before the code block's renderer, which would otherwise draw the TOML as code.
            html.ObjectRenderers.InsertBefore<CodeBlockRenderer>(new SilentRenderer<TomlFrontMatterBlock>());
        }
    }

    #endregion
}
