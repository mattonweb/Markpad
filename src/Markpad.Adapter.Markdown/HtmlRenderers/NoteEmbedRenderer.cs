namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.Parsers;
using Markpad.Adapter.Markdown.Services;

/// <summary>
/// Writes a note embed as <c>&lt;div class="markdown-embed"&gt;</c> holding the note's rendered text (PRD OBS-7).
/// </summary>
internal sealed class NoteEmbedRenderer : HtmlObjectRenderer<NoteEmbedBlock>
{
    #region Private Fields

    /// <summary>
    /// Renders the embedded note.
    /// </summary>
    private readonly NoteEmbeds _embeds;

    /// <summary>
    /// The pipeline the embedded note is parsed with, the one this renderer belongs to.
    /// </summary>
    private readonly MarkdownPipeline _pipeline;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="NoteEmbedRenderer"/> class.
    /// </summary>
    /// <param name="embeds">Renders the embedded note.</param>
    /// <param name="pipeline">The pipeline the embedded note is parsed with.</param>
    public NoteEmbedRenderer(NoteEmbeds embeds, MarkdownPipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(embeds);
        ArgumentNullException.ThrowIfNull(pipeline);
        this._embeds = embeds;
        this._pipeline = pipeline;
    }

    #endregion

    #region Protected Methods

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, NoteEmbedBlock obj)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(obj);
        renderer.EnsureLine();
        renderer.Write("<div class=\"markdown-embed\"").WriteAttributes(obj).WriteLine(">");
        string html = this._embeds.Render(obj.Target, ObsidianHtmlRenderer.ScopeOf(renderer), this._pipeline);
        renderer.WriteLine(html.TrimEnd('\n'));
        renderer.WriteLine("</div>");
    }

    #endregion
}
