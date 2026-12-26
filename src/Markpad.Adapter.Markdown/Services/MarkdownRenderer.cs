namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Markdig;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.HtmlRenderers;

/// <summary>
/// Renders Markdown the way GitHub does: parse, mark each block with its offset, move table alignment into
/// attributes, write HTML, give images addresses the page can load, sanitize, and read the links that remain. The
/// outline and properties come from the syntax tree rather than from the HTML.
/// </summary>
internal sealed class MarkdownRenderer : IMarkdownRenderer
{
    #region Private Fields

    /// <summary>
    /// The one pipeline every render uses.
    /// </summary>
    private readonly MarkdownPipeline _pipeline;

    /// <summary>
    /// Turns the HTML Markdig wrote into the sanitized body, with its images and links.
    /// </summary>
    private readonly HtmlBodyComposer _composer;

    /// <summary>
    /// Remembers each render's image tokens for the image reader.
    /// </summary>
    private readonly ImageCatalog _catalog;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownRenderer"/> class.
    /// </summary>
    /// <param name="composer">Turns the HTML Markdig wrote into the sanitized body, with its images and links.</param>
    /// <param name="catalog">Remembers each render's image tokens for the image reader.</param>
    /// <param name="obsidian">Adds Obsidian's syntax to the pipeline.</param>
    public MarkdownRenderer(HtmlBodyComposer composer, ImageCatalog catalog, ObsidianExtension obsidian)
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(obsidian);
        this._pipeline = MarkdownPipelineFactory.Create(obsidian);
        this._composer = composer;
        this._catalog = catalog;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public RenderedDocument Render(MarkdownSource source, DocumentLocation? location, RenderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (source.Value is null)
        {
            // Only a default MarkdownSource has no text; its constructor refuses null.
            throw new ArgumentException("The source has no text.", nameof(source));
        }

        MarkdownDocument? document = this.TryParse(source.Value);
        if (document is null)
        {
            return NestedTooDeeply();
        }

        SourceOffsetAnnotator.Annotate(document);
        TableAlignmentConverter.Convert(document);
        TaskMark? tasks = MarkTasks(document, options);
        string? markdownHtml = this.TryWriteHtml(document, location);
        if (markdownHtml is null)
        {
            return NestedTooDeeply();
        }

        CodeBlock? frontMatter = FrontMatterBlocks.Find(document);
        PropertiesSection properties = PropertiesSectionWriter.Write(frontMatter);
        HtmlFragment propertiesHtml = properties.Html;
        RenderedBody body = this._composer.Compose(propertiesHtml.Value + markdownHtml, location, options, tasks);
        this._catalog.Remember(location, body.Images);
        return new RenderedDocument
        {
            Outcome = RenderOutcome.Rendered,
            Body = body.Html,
            Outline = OutlineReader.Read(document),
            Blocks = OutlineReader.ReadBlocks(document),
            Properties = properties.Properties,
            Links = body.Links,
            Images = body.Images,
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Marks the document's tasks, when the render lets them be ticked.
    /// </summary>
    /// <param name="document">The syntax tree.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>The secret they are marked with, or <see langword="null"/> when they stay read-only.</returns>
    private static TaskMark? MarkTasks(MarkdownDocument document, RenderOptions options)
    {
        if (!options.EnablesTasks)
        {
            return null;
        }

        TaskMark mark = new TaskMark { Secret = Guid.NewGuid() };
        TaskBoxes.Mark(document, mark);
        return mark;
    }

    /// <summary>
    /// Gives the result for text Markdig refused.
    /// </summary>
    /// <returns>An empty document that says why.</returns>
    private static RenderedDocument NestedTooDeeply()
    {
        return new RenderedDocument
        {
            Outcome = RenderOutcome.NestedTooDeeply,
            Body = new HtmlFragment(string.Empty),
            Outline = [],
            Properties = [],
            Links = [],
            Images = [],
        };
    }

    /// <summary>
    /// Parses the text.
    /// </summary>
    /// <param name="text">The document's text, never <see langword="null"/>.</param>
    /// <returns>The syntax tree, or <see langword="null"/> when the text nests deeper than Markdig allows.</returns>
    private MarkdownDocument? TryParse(string text)
    {
        try
        {
            return Markdown.Parse(text, this._pipeline);
        }
        catch (ArgumentException)
        {
            // Markdig's nesting limit, as in thousands of '>' in a row. The text is not null, so nothing else here
            // throws this type.
            return null;
        }
    }

    /// <summary>
    /// Writes the syntax tree as HTML, with wikilinks and embeds resolved from the document's folder.
    /// </summary>
    /// <param name="document">The syntax tree.</param>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <returns>The HTML, or <see langword="null"/> when inlines nest deeper than Markdig's renderer allows.</returns>
    private string? TryWriteHtml(MarkdownDocument document, DocumentLocation? location)
    {
        try
        {
            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                LinkScope scope = new LinkScope { Location = location, Page = location, Embedders = [] };
                ObsidianHtmlRenderer renderer = new ObsidianHtmlRenderer(writer, scope);
                this._pipeline.Setup(renderer);
                renderer.Render(document);
                writer.Flush();
                return writer.ToString();
            }
        }
        catch (ArgumentException)
        {
            // Markdig's nesting limit while writing, as in thousands of '*' in a row.
            return null;
        }
    }

    #endregion
}
