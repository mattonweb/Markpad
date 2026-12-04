namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Linq;
using Markdig;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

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
    public MarkdownRenderer(HtmlBodyComposer composer, ImageCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(catalog);
        this._pipeline = MarkdownPipelineFactory.Create();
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
        string? markdownHtml = this.TryWriteHtml(document);
        if (markdownHtml is null)
        {
            return NestedTooDeeply();
        }

        YamlFrontMatterBlock? frontMatter = document.OfType<YamlFrontMatterBlock>().FirstOrDefault();
        PropertiesSection properties = PropertiesSectionWriter.Write(frontMatter);
        HtmlFragment propertiesHtml = properties.Html;
        RenderedBody body = this._composer.Compose(propertiesHtml.Value + markdownHtml, location, options);
        this._catalog.Remember(location, body.Images);
        return new RenderedDocument
        {
            Outcome = RenderOutcome.Rendered,
            Body = body.Html,
            Outline = OutlineReader.Read(document),
            Properties = properties.Properties,
            Links = body.Links,
            Images = body.Images,
        };
    }

    #endregion

    #region Private Methods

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
    /// Writes the syntax tree as HTML.
    /// </summary>
    /// <param name="document">The syntax tree.</param>
    /// <returns>The HTML, or <see langword="null"/> when inlines nest deeper than Markdig's renderer allows.</returns>
    private string? TryWriteHtml(MarkdownDocument document)
    {
        try
        {
            return document.ToHtml(this._pipeline);
        }
        catch (ArgumentException)
        {
            // Markdig's nesting limit while writing, as in thousands of '*' in a row.
            return null;
        }
    }

    #endregion
}
