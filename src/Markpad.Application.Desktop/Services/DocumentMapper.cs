namespace Markpad.Application.Desktop.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Maps a tab's session text for Live Preview, off the user-interface thread (docs/SDD.md section 4.4).
/// </summary>
internal sealed class DocumentMapper
{
    /// <summary>
    /// A short invented document with one of each entry kind, which the first map at start runs over.
    /// </summary>
    private const string WarmUpText = "---\ntitle: Warm up\n---\n# Seeds\n\nSow **beans** and *peas*, see "
        + "[notes](notes.md).\n\n- [ ] Water\n- Dig\n\n> [!TIP]\n> Mulch.\n\n| Bed | Crop |\n|---|---|\n"
        + "| 1 | Leek |\n\n```python\nrows = 4\n```\n\n$$\nA = l w\n$$\n";

    /// <summary>
    /// Maps the text.
    /// </summary>
    private readonly ILivePreviewMapper _mapper;

    /// <summary>
    /// Gives the settings in effect, which say whether remote images load.
    /// </summary>
    private readonly ISettingsStore _settings;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentMapper"/> class.
    /// </summary>
    /// <param name="mapper">Maps the text.</param>
    /// <param name="settings">Gives the settings in effect, which say whether remote images load.</param>
    public DocumentMapper(ILivePreviewMapper mapper, ISettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ArgumentNullException.ThrowIfNull(settings);
        this._mapper = mapper;
        this._settings = settings;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Maps a document's text near the view.
    /// </summary>
    /// <param name="location">
    /// The file the text came from, which relative links and images resolve against, or <see langword="null"/> for an
    /// untitled tab.
    /// </param>
    /// <param name="text">The session text.</param>
    /// <param name="visible">The part of the text in view.</param>
    /// <param name="cancellationToken">A token that cancels the map before it starts.</param>
    /// <returns>The map.</returns>
    public Task<LivePreviewMap> MapAsync(
        DocumentLocation? location,
        SessionText text,
        SourceRange visible,
        CancellationToken cancellationToken = default)
    {
        MarkdownSource source = new MarkdownSource(text.Value);
        RenderOptions options = RenderSettings.For(this._settings.Current);
        return Task.Run(() => this._mapper.Map(source, location, visible, options), cancellationToken);
    }

    /// <summary>
    /// Maps a short document on a background thread, so the first real map does not wait while the JIT compiles
    /// Markdig, the mapper and the sanitizer: spike 6 measured 270 to 510 ms for that.
    /// </summary>
    /// <returns>A task that completes when the map is made.</returns>
    public Task WarmUpAsync()
    {
        SourceRange all = new SourceRange(new SourceOffset(0), new SourceOffset(WarmUpText.Length));
        return this.MapAsync(null, new SessionText(WarmUpText), all, CancellationToken.None);
    }

    #endregion Public Methods
}
