namespace Markpad.Adapter.Markdown.HtmlRenderers;

using System;
using System.IO;
using Markdig.Renderers;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Markdig's HTML renderer, carrying where one render's wikilinks and embeds resolve from, so the renderers of those
/// nodes need no other state.
/// </summary>
internal sealed class ObsidianHtmlRenderer : HtmlRenderer
{
    #region Private Fields

    /// <summary>
    /// The scope used when a node is written by a plain Markdig renderer: nothing resolves.
    /// </summary>
    private static readonly LinkScope NoScope = new LinkScope { Location = null, Page = null, Embedders = [] };

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ObsidianHtmlRenderer"/> class.
    /// </summary>
    /// <param name="writer">Where the HTML goes.</param>
    /// <param name="scope">Where the render's links resolve from.</param>
    public ObsidianHtmlRenderer(TextWriter writer, LinkScope scope)
        : base(writer)
    {
        ArgumentNullException.ThrowIfNull(scope);
        this.Scope = scope;
    }

    #endregion

    #region Public Properties

    /// <summary>
    /// Gets where the render's links resolve from.
    /// </summary>
    public LinkScope Scope { get; }

    #endregion

    #region Public Methods

    /// <summary>
    /// Gives the scope a renderer carries.
    /// </summary>
    /// <param name="renderer">The renderer writing a node.</param>
    /// <returns>Its scope, or one where nothing resolves for a plain Markdig renderer.</returns>
    public static LinkScope ScopeOf(HtmlRenderer renderer)
    {
        return renderer is ObsidianHtmlRenderer obsidian ? obsidian.Scope : NoScope;
    }

    #endregion
}
