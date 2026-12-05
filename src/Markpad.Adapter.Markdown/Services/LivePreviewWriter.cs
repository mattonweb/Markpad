namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO;
using System.Net;
using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.HtmlRenderers;

/// <summary>
/// Writes HTML for one Live Preview map with one Markdig renderer, so each widget and each link address does not pay
/// for setting up a renderer of its own. Used by one thread at a time, for one map.
/// </summary>
internal sealed class LivePreviewWriter : IDisposable
{
    #region Private Fields

    /// <summary>
    /// Holds what the renderer writes, cleared before each node.
    /// </summary>
    private readonly StringWriter _output = new StringWriter(CultureInfo.InvariantCulture);

    /// <summary>
    /// Writes HTML with the pipeline's renderers.
    /// </summary>
    private readonly HtmlRenderer _renderer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewWriter"/> class.
    /// </summary>
    /// <param name="pipeline">The pipeline the text was parsed with.</param>
    /// <param name="scope">Where the map's wikilinks and embeds resolve from.</param>
    public LivePreviewWriter(MarkdownPipeline pipeline, LinkScope scope)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(scope);
        this._renderer = new ObsidianHtmlRenderer(this._output, scope);
        pipeline.Setup(this._renderer);
    }

    #endregion

    #region Public Properties

    /// <summary>
    /// Gets how deeply the pipeline lets Markdown nest, which Read mode's renderer enforces too.
    /// </summary>
    public int NestingLimit => this._renderer.MaximumNestingDepth;

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes one node's HTML.
    /// </summary>
    /// <param name="node">The block or inline.</param>
    /// <returns>The HTML, not yet sanitized.</returns>
    public string Html(MarkdownObject node)
    {
        ArgumentNullException.ThrowIfNull(node);
        this._output.GetStringBuilder().Clear();
        this._renderer.Render(node);
        return this.Take();
    }

    /// <summary>
    /// Gives a link's address as Read mode's HTML carries it in <c>href</c>, as the attribute's value reads back, so
    /// Live Preview reports the same address for the same link.
    /// </summary>
    /// <param name="url">The address as the Markdown holds it.</param>
    /// <returns>The address.</returns>
    public LinkAddress Address(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        this._output.GetStringBuilder().Clear();
        this._renderer.WriteEscapeUrl(url);
        return new LinkAddress(WebUtility.HtmlDecode(this.Take()));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this._output.Dispose();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives what the renderer wrote, then ends its line, so the next node starts as if it were the first rather
    /// than after a line break the renderer thinks it owes. The line break goes when the output is next cleared.
    /// </summary>
    /// <returns>What the renderer wrote.</returns>
    private string Take()
    {
        this._output.Flush();
        string written = this._output.ToString();
        this._renderer.EnsureLine();
        return written;
    }

    #endregion
}
