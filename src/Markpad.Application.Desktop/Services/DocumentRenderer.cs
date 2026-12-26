namespace Markpad.Application.Desktop.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Renders a tab's session text, off the user-interface thread. The workspace reads the file, so the
/// text arrives with every line ending as <c>\n</c>, as the renderer expects (docs/SDD.md section 4.1).
/// </summary>
internal sealed class DocumentRenderer
{
    /// <summary>
    /// Renders the text.
    /// </summary>
    private readonly IMarkdownRenderer _renderer;

    /// <summary>
    /// Gives the settings in effect, which say whether remote images load.
    /// </summary>
    private readonly ISettingsStore _settings;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentRenderer"/> class.
    /// </summary>
    /// <param name="renderer">Renders the text.</param>
    /// <param name="settings">Gives the settings in effect, which say whether remote images load.</param>
    public DocumentRenderer(IMarkdownRenderer renderer, ISettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(settings);
        this._renderer = renderer;
        this._settings = settings;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Renders a document's text as a view, with every checkbox read-only.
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
        return this.RenderAsync(location, text, RenderSettings.For(this._settings.Current), cancellationToken);
    }

    /// <summary>
    /// Renders a document's text for Read mode, where the document's own tasks can be ticked (PRD NAV-9).
    /// </summary>
    /// <param name="location">
    /// The file the text came from, which relative links and images resolve against, or <see langword="null"/> for an
    /// untitled tab.
    /// </param>
    /// <param name="text">The session text.</param>
    /// <param name="cancellationToken">A token that cancels the render before it starts.</param>
    /// <returns>The rendered document.</returns>
    public Task<RenderedDocument> RenderToReadAsync(
        DocumentLocation? location,
        SessionText text,
        CancellationToken cancellationToken = default)
    {
        return this.RenderAsync(location, text, RenderSettings.ToRead(this._settings.Current), cancellationToken);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Renders a document's text off the user-interface thread.
    /// </summary>
    /// <param name="location">The file the text came from, or <see langword="null"/> for an untitled tab.</param>
    /// <param name="text">The session text.</param>
    /// <param name="options">The render's options.</param>
    /// <param name="cancellationToken">A token that cancels the render before it starts.</param>
    /// <returns>The rendered document.</returns>
    private Task<RenderedDocument> RenderAsync(
        DocumentLocation? location,
        SessionText text,
        RenderOptions options,
        CancellationToken cancellationToken)
    {
        MarkdownSource source = new MarkdownSource(text.Value);
        return Task.Run(() => this._renderer.Render(source, location, options), cancellationToken);
    }

    #endregion Private Methods
}
