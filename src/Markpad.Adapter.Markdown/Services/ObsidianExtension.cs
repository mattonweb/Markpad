namespace Markpad.Adapter.Markdown.Services;

using System;
using Markdig;
using Markdig.Parsers;
using Markdig.Parsers.Inlines;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markpad.Adapter.Markdown.HtmlRenderers;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Adds Obsidian's syntax to the pipeline (docs/SDD.md section 4.2): wikilinks and embeds, callouts, comments, tags
/// and block identifiers. Its parsers run before Markdig's link parser, which would otherwise read <c>[[</c> and
/// <c>[!</c> as brackets.
/// </summary>
internal sealed class ObsidianExtension : IMarkdownExtension
{
    #region Private Fields

    /// <summary>
    /// Resolves wikilinks and embeds.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    /// <summary>
    /// Renders note embeds.
    /// </summary>
    private readonly NoteEmbeds _embeds;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ObsidianExtension"/> class.
    /// </summary>
    /// <param name="resolver">Resolves wikilinks and embeds.</param>
    /// <param name="embeds">Renders note embeds.</param>
    public ObsidianExtension(WikiLinkResolver resolver, NoteEmbeds embeds)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(embeds);
        this._resolver = resolver;
        this._embeds = embeds;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public void Setup(MarkdownPipelineBuilder pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        pipeline.BlockParsers.InsertBefore<ParagraphBlockParser>(new CommentBlockParser());
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new CalloutParser());
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new WikiLinkParser());
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new CommentInlineParser());
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new TagParser());
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new BlockReferenceParser());
        pipeline.DocumentProcessed += ObsidianDocumentProcessor.Process;
    }

    /// <inheritdoc/>
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        if (renderer is not HtmlRenderer html)
        {
            return;
        }

        html.ObjectRenderers.InsertBefore<QuoteBlockRenderer>(new CalloutRenderer());
        html.ObjectRenderers.Add(new WikiLinkRenderer(this._resolver));
        html.ObjectRenderers.Add(new EmbedRenderer(this._resolver));
        html.ObjectRenderers.Add(new NoteEmbedRenderer(this._embeds, pipeline));
        html.ObjectRenderers.Add(new TagRenderer());
        html.ObjectRenderers.Add(new SilentRenderer<CommentInline>());
        html.ObjectRenderers.Add(new SilentRenderer<CommentBlock>());
        html.ObjectRenderers.Add(new SilentRenderer<BlockReferenceInline>());
        html.ObjectRenderers.Add(new SilentRenderer<CalloutMarkerInline>());
    }

    #endregion
}
