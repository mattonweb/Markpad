namespace Markpad.Application.Desktop.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Pages;

/// <summary>
/// Renders a tab's session text for Read mode, off the user-interface thread. The workspace reads the file, so the
/// text arrives with every line ending as <c>\n</c>, as the renderer expects (docs/SDD.md section 4.1).
/// </summary>
internal sealed class DocumentRenderer
{
    /// <summary>
    /// The render options: remote images load, as PRD open question 3 decided, until the setting arrives in
    /// milestone 8; local images are served under the page's image host.
    /// </summary>
    private static readonly RenderOptions Options = new RenderOptions
    {
        AllowRemoteImages = true,
        ImageBaseAddress = PageAddresses.ImageBase,
    };

    /// <summary>
    /// Renders the text.
    /// </summary>
    private readonly IMarkdownRenderer _renderer;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentRenderer"/> class.
    /// </summary>
    /// <param name="renderer">Renders the text.</param>
    public DocumentRenderer(IMarkdownRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        this._renderer = renderer;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Renders a document's text.
    /// </summary>
    /// <param name="location">
    /// The file the text came from, which relative links and images resolve against, or <see langword="null"/> for an
    /// untitled tab.
    /// </param>
    /// <param name="text">The session text.</param>
    /// <param name="cancellationToken">A token that cancels the render before it starts.</param>
    /// <returns>The rendered document.</returns>
    public Task<RenderedDocument> RenderAsync(
        DocumentLocation? location,
        SessionText text,
        CancellationToken cancellationToken = default)
    {
        MarkdownSource source = new MarkdownSource(text.Value);
        return Task.Run(() => this._renderer.Render(source, location, Options), cancellationToken);
    }

    #endregion Public Methods
}
