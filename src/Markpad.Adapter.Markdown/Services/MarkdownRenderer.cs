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
/// attributes, write HTML, sanitize it, and read the outline and properties from the syntax tree rather than from
/// the HTML.
/// </summary>
internal sealed class MarkdownRenderer : IMarkdownRenderer
{
    #region Private Fields

    /// <summary>
    /// The one pipeline every render uses.
    /// </summary>
    private readonly MarkdownPipeline _pipeline;

    /// <summary>
    /// Removes everything from the HTML that could run script.
    /// </summary>
    private readonly HtmlBodySanitizer _sanitizer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownRenderer"/> class.
    /// </summary>
    /// <param name="sanitizer">Removes everything from the HTML that could run script.</param>
    public MarkdownRenderer(HtmlBodySanitizer sanitizer)
    {
        ArgumentNullException.ThrowIfNull(sanitizer);
        this._pipeline = MarkdownPipelineFactory.Create();
        this._sanitizer = sanitizer;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public RenderedDocument Render(MarkdownSource source)
    {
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
        return new RenderedDocument
        {
            Outcome = RenderOutcome.Rendered,
            Body = this._sanitizer.Sanitize(propertiesHtml.Value + markdownHtml),
            Outline = OutlineReader.Read(document),
            Properties = properties.Properties,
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
