namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Keeps the selected Live Preview tab's map current (docs/SDD.md section 4.4): it maps the newest text after edits
/// pause for 80 ms, at once when the page asks because the cursor left a line it changed, and again when the view
/// scrolls past what the last map covered. Maps run off the user-interface thread; one that finishes after a newer
/// one was sent is dropped. It runs on the user-interface thread.
/// </summary>
internal sealed class LivePreviewPresenter
{
    /// <summary>
    /// How many characters a tab is taken to show before the page reports its view.
    /// </summary>
    private const int UnreportedView = 4000;

    /// <summary>
    /// How long edits must pause before the newest text is mapped.
    /// </summary>
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(80);

    /// <summary>
    /// The document page.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Maps the text.
    /// </summary>
    private readonly DocumentMapper _mapper;

    /// <summary>
    /// Finds a tab's latest snapshot while it is the selected tab, or gives <see langword="null"/>.
    /// </summary>
    private readonly Func<TabId, TabSnapshot?> _findShown;

    /// <summary>
    /// Takes each map once the page has it, for the outline and the links.
    /// </summary>
    private readonly Action<TabId, LivePreviewMap> _mapped;

    /// <summary>
    /// Gets how the page shows a tab, which for a Live Preview tab too long to map is Source.
    /// </summary>
    private readonly Func<TabSnapshot, PageMode> _pageModeOf;

    /// <summary>
    /// The part of each tab's text the page last reported in view.
    /// </summary>
    private readonly Dictionary<TabId, SourceRange> _views = [];

    /// <summary>
    /// Cancels the pause before the next map.
    /// </summary>
    private CancellationTokenSource _pause = new CancellationTokenSource();

    /// <summary>
    /// The newest map sent to the page, or <see langword="null"/>.
    /// </summary>
    private SentMap? _sent;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LivePreviewPresenter"/> class.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="mapper">Maps the text.</param>
    /// <param name="findShown">Finds a tab's latest snapshot while it is the selected tab.</param>
    /// <param name="mapped">Takes each map once the page has it.</param>
    /// <param name="pageModeOf">Gets how the page shows a tab.</param>
    public LivePreviewPresenter(
        IDocumentPage page,
        DocumentMapper mapper,
        Func<TabId, TabSnapshot?> findShown,
        Action<TabId, LivePreviewMap> mapped,
        Func<TabSnapshot, PageMode> pageModeOf)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(mapper);
        ArgumentNullException.ThrowIfNull(findShown);
        ArgumentNullException.ThrowIfNull(mapped);
        ArgumentNullException.ThrowIfNull(pageModeOf);
        this._page = page;
        this._mapper = mapper;
        this._findShown = findShown;
        this._mapped = mapped;
        this._pageModeOf = pageModeOf;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Maps a tab's newest text once edits pause.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Schedule(TabId tab)
    {
        CancellationToken token = this.RestartPause();
        _ = this.MapAfterPauseAsync(tab, token);
    }

    /// <summary>
    /// Maps a tab's newest text now, unless the page already has its map: when the tab is shown, and when the cursor
    /// left a line the page has not seen mapped.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the map, or at once when there is nothing to map.</returns>
    public async Task MapNowAsync(TabId tab)
    {
        this.RestartPause();
        await this.MapAsync(tab).ConfigureAwait(true);
    }

    /// <summary>
    /// Notes what the page shows of a tab, and maps it again when the view went past what the last map covered.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="from">The first offset in view.</param>
    /// <param name="to">The last offset in view.</param>
    public void OnVisibleRange(TabId tab, SourceOffset from, SourceOffset to)
    {
        if (to.Value < from.Value)
        {
            return;
        }

        this._views[tab] = new SourceRange(from, to);
        if (this._sent is { } sent && sent.Tab == tab && !sent.Covers(this._views[tab]))
        {
            _ = this.MapNowAsync(tab);
        }
    }

    /// <summary>
    /// Forgets the maps sent to the page, after the page loaded again or was handed a tab's text again, so the next
    /// map is sent whatever its version.
    /// </summary>
    public void Forget()
    {
        this.RestartPause();
        this._sent = null;
    }

    /// <summary>
    /// Forgets a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Close(TabId tab)
    {
        this._views.Remove(tab);
        if (this._sent?.Tab == tab)
        {
            this._sent = null;
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Cancels the pause before the next map and starts another.
    /// </summary>
    /// <returns>The new pause's token.</returns>
    private CancellationToken RestartPause()
    {
        this._pause.Cancel();
        this._pause.Dispose();
        this._pause = new CancellationTokenSource();
        return this._pause.Token;
    }

    /// <summary>
    /// Waits for the pause, then maps, unless another edit or a map ended the pause first.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="token">The pause's token.</param>
    /// <returns>A task that completes when the page has the map, or when the pause was ended.</returns>
    private async Task MapAfterPauseAsync(TabId tab, CancellationToken token)
    {
        try
        {
            await Task.Delay(Pause, token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await this.MapAsync(tab).ConfigureAwait(true);
    }

    /// <summary>
    /// Maps the selected tab's newest text near its view and hands the map, and the headings it found, to the page.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the map, or at once when there is nothing to map.</returns>
    private async Task MapAsync(TabId tab)
    {
        TabSnapshot? snapshot = this._findShown(tab);
        if (snapshot?.Text is not SessionText text || this._pageModeOf(snapshot) != PageMode.LivePreview)
        {
            return;
        }

        SourceRange view = this.ViewOf(snapshot);
        if (this._sent is { } sent && sent.Tab == tab && sent.Version == snapshot.Version && sent.Covers(view))
        {
            return;
        }

        DocumentLocation? location = snapshot.Path is DocumentPath path ? new DocumentLocation(path.Value) : null;
        LivePreviewMap map = await this._mapper
            .MapAsync(location, text, view, CancellationToken.None)
            .ConfigureAwait(true);
        if (this._sent is { } newer && newer.Tab == tab && newer.Version.Value > snapshot.Version.Value)
        {
            return;
        }

        this._sent = new SentMap { Tab = tab, Version = snapshot.Version, Covered = map.Covered };
        await this._page.ShowMapAsync(tab, snapshot.Version, map).ConfigureAwait(true);
        await this._page.ShowHeadingsAsync(tab, map.Outline).ConfigureAwait(true);
        this._mapped(tab, map);
    }

    /// <summary>
    /// Gets the part of a tab's text in view, within the text: what the page last reported, or a screen from where it
    /// was scrolled.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The range.</returns>
    private SourceRange ViewOf(TabSnapshot tab)
    {
        if (this._views.TryGetValue(tab.Id, out SourceRange view))
        {
            int end = tab.Text?.Value.Length ?? 0;
            return new SourceRange(
                new SourceOffset(Math.Min(view.From.Value, end)),
                new SourceOffset(Math.Min(view.To.Value, end)));
        }

        int length = tab.Text?.Value.Length ?? 0;
        int top = Math.Min(tab.ScrollTop.Value, length);
        return new SourceRange(new SourceOffset(top), new SourceOffset(Math.Min(top + UnreportedView, length)));
    }

    #endregion Private Methods
}
