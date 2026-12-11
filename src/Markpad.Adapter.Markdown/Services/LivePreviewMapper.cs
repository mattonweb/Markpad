namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Markdig;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Maps Markdown text to what Live Preview draws over it (docs/SDD.md section 4.4). It parses with the same pipeline
/// as Read mode and renders widgets with the same composer, so the two agree (PRD LIVE-6). The whole text is parsed,
/// which takes a few milliseconds for 100 KB, and only the blocks near the view are mapped.
/// </summary>
internal sealed class LivePreviewMapper : ILivePreviewMapper
{
    #region Private Fields

    /// <summary>
    /// The pipeline every map parses with, the same as Read mode's.
    /// </summary>
    private readonly MarkdownPipeline _pipeline;

    /// <summary>
    /// Maps the blocks.
    /// </summary>
    private readonly LivePreviewBlocks _blocks;

    /// <summary>
    /// Resolves the mapped links.
    /// </summary>
    private readonly HtmlBodyComposer _composer;

    /// <summary>
    /// Remembers each map's image tokens for the image reader.
    /// </summary>
    private readonly ImageCatalog _catalog;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewMapper"/> class.
    /// </summary>
    /// <param name="blocks">Maps the blocks.</param>
    /// <param name="composer">Resolves the mapped links.</param>
    /// <param name="catalog">Remembers each map's image tokens for the image reader.</param>
    /// <param name="obsidian">Adds Obsidian's syntax to the pipeline.</param>
    public LivePreviewMapper(
        LivePreviewBlocks blocks,
        HtmlBodyComposer composer,
        ImageCatalog catalog,
        ObsidianExtension obsidian)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(obsidian);
        this._pipeline = MarkdownPipelineFactory.Create(obsidian);
        this._blocks = blocks;
        this._composer = composer;
        this._catalog = catalog;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public LivePreviewMap Map(
        MarkdownSource source,
        DocumentLocation? location,
        SourceRange visibleRange,
        RenderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (source.Value is null)
        {
            // Only a default MarkdownSource has no text; its constructor refuses null.
            throw new ArgumentException("The source has no text.", nameof(source));
        }

        LinkScope links = new LinkScope { Location = location, Page = location, Embedders = [] };
        using (LivePreviewWriter writer = new LivePreviewWriter(this._pipeline, links))
        {
            return this.TryMap(new LivePreviewScope
            {
                Source = source,
                Covered = Cover(visibleRange, source.Value.Length),
                Location = location,
                Links = links,
                Options = options,
                Writer = writer,
            });
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Works out the range to map: the visible range and two screens either side, within the text.
    /// </summary>
    /// <param name="visible">The visible range, which may name a longer text than this version.</param>
    /// <param name="length">The text's length.</param>
    /// <returns>The range.</returns>
    private static SourceRange Cover(SourceRange visible, int length)
    {
        int from = Math.Min(visible.From.Value, length);
        int to = Math.Min(visible.To.Value, length);
        int screen = Math.Max(to - from, 1);
        return LivePreviewEntries.Range(Math.Max(0, from - (2 * screen)), Math.Min(length, to + (2 * screen)));
    }

    /// <summary>
    /// Gives the map for text Markdig refused.
    /// </summary>
    /// <param name="covered">The range the map would have covered.</param>
    /// <returns>An empty map that says why.</returns>
    private static LivePreviewMap Unmapped(SourceRange covered)
    {
        return new LivePreviewMap
        {
            Outcome = RenderOutcome.NestedTooDeeply,
            Covered = covered,
            Entries = [],
            Outline = [],
            Links = [],
            Images = [],
        };
    }

    /// <summary>
    /// Parses and maps the text, or gives an empty map when Markdig refuses it.
    /// </summary>
    /// <param name="scope">The map being made.</param>
    /// <returns>The map.</returns>
    private LivePreviewMap TryMap(LivePreviewScope scope)
    {
        try
        {
            return this.MapDocument(Markdown.Parse(scope.Source.Value, this._pipeline), scope);
        }
        catch (ArgumentException)
        {
            // Markdig's nesting limit, as in thousands of '>' or '*' in a row, while parsing or writing a widget.
            return Unmapped(scope.Covered);
        }
    }

    /// <summary>
    /// Maps a parsed document.
    /// </summary>
    /// <param name="document">The syntax tree.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The map.</returns>
    private LivePreviewMap MapDocument(MarkdownDocument document, LivePreviewScope scope)
    {
        TableAlignmentConverter.Convert(document);
        LivePreviewEntry[] entries = this._blocks.Map(document, scope)
            .OrderBy(static entry => entry.Range.From.Value)
            .ToArray();
        ImageResource[] images = entries.OfType<LivePreviewWidget>().SelectMany(static widget => widget.Images).ToArray();
        this._catalog.RememberLivePreview(scope.Location, images);
        return new LivePreviewMap
        {
            Outcome = RenderOutcome.Rendered,
            Covered = scope.Covered,
            Entries = entries,
            Outline = OutlineReader.Read(document),
            Blocks = OutlineReader.ReadBlocks(document),
            Links = this.ResolveLinks(entries, scope),
            Images = images,
        };
    }

    /// <summary>
    /// Resolves each distinct link address the entries hold, the way Read mode resolves its links: the addresses of
    /// link styles, and of the links inside widgets, such as a table's, so a Ctrl+click on either can be followed.
    /// </summary>
    /// <param name="entries">The entries.</param>
    /// <param name="scope">The map being made.</param>
    /// <returns>The resolved links.</returns>
    private DocumentLink[] ResolveLinks(LivePreviewEntry[] entries, LivePreviewScope scope)
    {
        IEnumerable<LinkAddress> styled = entries.OfType<LivePreviewStyle>()
            .Where(static style => style.Address is not null)
            .Select(static style => style.Address!.Value);
        IEnumerable<LinkAddress> inWidgets = entries
            .OfType<LivePreviewWidget>()
            .SelectMany(static widget => widget.Links);
        string[] anchors = styled.Concat(inWidgets)
            .Select(static address => address.Value)
            .Distinct(StringComparer.Ordinal)
            .Select(static address => "<a href=\"" + WebUtility.HtmlEncode(address) + "\"></a>")
            .ToArray();
        return anchors.Length == 0
            ? []
            : this._composer.Compose(string.Concat(anchors), scope.Location, scope.Options).Links;
    }

    #endregion
}
