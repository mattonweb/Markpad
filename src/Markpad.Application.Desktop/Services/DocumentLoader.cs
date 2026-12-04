namespace Markpad.Application.Desktop.Services;

using System;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Pages;

/// <summary>
/// Reads a Markdown file and renders it for Read mode. A stand-in for milestone 2 only: milestone 3 moves reading into
/// <c>Markpad.Adapter.Documents</c>, with the 10 MB limit, the text check and the encoding and line-ending round trip,
/// and the workflow into <c>Markpad.Orchestrator.Workspace</c> (docs/SDD.md section 12). Until then it reads UTF-8,
/// or the encoding a byte-order mark names, and gives every line ending as <c>\n</c>, as the renderer expects
/// (section 4.1).
/// </summary>
internal sealed class DocumentLoader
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
    /// Reads the file.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Renders the text.
    /// </summary>
    private readonly IMarkdownRenderer _renderer;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentLoader"/> class.
    /// </summary>
    /// <param name="fileSystem">Reads the file.</param>
    /// <param name="renderer">Renders the text.</param>
    public DocumentLoader(IFileSystem fileSystem, IMarkdownRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(renderer);
        this._fileSystem = fileSystem;
        this._renderer = renderer;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Reads and renders a document, off the UI thread.
    /// </summary>
    /// <param name="location">The file.</param>
    /// <param name="cancellationToken">Cancels the read and the render.</param>
    /// <returns>The rendered document.</returns>
    /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
    public async Task<RenderedDocument> LoadAsync(
        DocumentLocation location,
        CancellationToken cancellationToken = default)
    {
        string text = await this._fileSystem.File
            .ReadAllTextAsync(location.Value, cancellationToken)
            .ConfigureAwait(false);
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        MarkdownSource source = new MarkdownSource(normalized);
        return await Task
            .Run(() => this._renderer.Render(source, location, Options), cancellationToken)
            .ConfigureAwait(false);
    }

    #endregion Public Methods
}
