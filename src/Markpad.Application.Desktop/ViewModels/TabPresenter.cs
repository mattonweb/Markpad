namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Shows tabs on the document page: hands the page each tab's text the first time, selects it in its mode, renders it
/// for Read mode and the outline, and waits for the page's last edits before a save (docs/SDD.md sections 4.3 and
/// 5.3). A Live Preview tab is mapped rather than rendered, by <see cref="LivePreviewPresenter"/>. It runs on the
/// user-interface thread.
/// </summary>
internal sealed class TabPresenter
{
    /// <summary>
    /// How long a save waits for the page's last edits. The page answers at once unless its process has hung.
    /// </summary>
    private static readonly TimeSpan FlushWait = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The document page.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Renders documents.
    /// </summary>
    private readonly DocumentRenderer _renderer;

    /// <summary>
    /// Gives the longest text Live Preview shows: the <c>previewSizeThreshold</c> setting (PRD QUAL-2).
    /// </summary>
    private readonly ISettingsStore _settings;

    /// <summary>
    /// The tabs whose text the page holds.
    /// </summary>
    private readonly HashSet<TabId> _held = [];

    /// <summary>
    /// The saves waiting for the page's last edits, by tab.
    /// </summary>
    private readonly Dictionary<TabId, TaskCompletionSource> _flushes = [];

    /// <summary>
    /// The version of the last rendered HTML sent to the page.
    /// </summary>
    private DocumentVersion _rendered = new DocumentVersion(0);

    /// <summary>
    /// The tab presented last. A tab whose text reaches the page after another tab was presented is not selected, so
    /// the page never ends showing an older tab than the window does.
    /// </summary>
    private TabId? _newest;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabPresenter"/> class.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="renderer">Renders documents.</param>
    /// <param name="settings">Gives the longest text Live Preview shows.</param>
    public TabPresenter(IDocumentPage page, DocumentRenderer renderer, ISettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(settings);
        this._page = page;
        this._renderer = renderer;
        this._settings = settings;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Gets how the page shows a tab: in its mode, except that a Live Preview tab too long for Live Preview shows in
    /// Source mode (PRD QUAL-2).
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns>The page's mode.</returns>
    public PageMode PageModeOf(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return tab.Mode switch
        {
            TabMode.Read => PageMode.Read,
            TabMode.Source => PageMode.Source,
            TabMode.PlainText => PageMode.PlainText,
            TabMode.Yaml => PageMode.Yaml,
            TabMode.Toml => PageMode.Toml,
            _ => this.IsTooLongToPreview(tab) ? PageMode.Source : PageMode.LivePreview,
        };
    }

    /// <summary>
    /// Gets whether a tab's text is too long for Live Preview, by the <c>previewSizeThreshold</c> setting (PRD QUAL-2).
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns><see langword="true"/> when Live Preview is unavailable for it.</returns>
    public bool IsTooLongToPreview(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return (tab.Text?.Value.Length ?? 0) > this._settings.Current.PreviewSizeThreshold.Characters;
    }

    /// <summary>
    /// Shows a loaded tab: hands the page its text if the page does not hold it, selects it, and renders it. Read mode
    /// shows the render; Source mode uses it for the outline, and hands its headings to the page for link completion.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns>
    /// The render, or <see langword="null"/> for a tab that is not Markdown, which is never parsed (PRD PLAIN-1,
    /// PLAIN-6), for a Live Preview tab, whose map gives the outline, and for a tab another tab was presented after
    /// while the page took its text.
    /// </returns>
    public async Task<RenderedDocument?> PresentAsync(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        PageMode mode = this.PageModeOf(tab);
        this._newest = tab.Id;
        if (this._held.Add(tab.Id))
        {
            await this._page.LoadAsync(tab, mode).ConfigureAwait(true);
        }

        if (!this.IsNewest(tab.Id))
        {
            return null;
        }

        await this._page.SelectAsync(tab.Id, mode).ConfigureAwait(true);
        if (!DocumentKinds.IsMarkdown(tab.Mode) || mode == PageMode.LivePreview)
        {
            return null;
        }

        DocumentLocation? location = tab.Path is DocumentPath path ? new DocumentLocation(path.Value) : null;
        RenderedDocument document = await this._renderer
            .RenderAsync(location, tab.Text ?? SessionText.Empty)
            .ConfigureAwait(true);
        if (mode == PageMode.Read)
        {
            this._rendered = this._rendered.Next();
            await this._page.ShowAsync(tab.Id, this._rendered, document.Body).ConfigureAwait(true);
            return document;
        }

        await this._page.ShowHeadingsAsync(tab.Id, document.Outline).ConfigureAwait(true);
        return document;
    }

    /// <summary>
    /// Makes the page drop its copy of a tab's text, so the next <see cref="PresentAsync"/> hands it the workspace's:
    /// after a reload, a resync, or Save As.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Invalidate(TabId tab)
    {
        this._held.Remove(tab);
    }

    /// <summary>
    /// Makes the page forget a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    public async Task CloseAsync(TabId tab)
    {
        this._held.Remove(tab);
        await this._page.CloseAsync(tab).ConfigureAwait(true);
    }

    /// <summary>
    /// Scrolls the shown tab to a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The offset.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    public async Task RevealAsync(TabId tab, SourceOffset position)
    {
        await this._page.RevealAsync(tab, position).ConfigureAwait(true);
    }

    /// <summary>
    /// Waits until the page has sent a tab's last edits, for a save. A tab the page does not hold has none.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the edits have arrived, or after two seconds.</returns>
    public async Task FlushAsync(TabId tab)
    {
        if (!this._held.Contains(tab))
        {
            return;
        }

        TaskCompletionSource flushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._flushes[tab] = flushed;
        await this._page.FlushAsync(tab).ConfigureAwait(true);
        await Task.WhenAny(flushed.Task, Task.Delay(FlushWait)).ConfigureAwait(true);
        this._flushes.Remove(tab);
    }

    /// <summary>
    /// Ends the wait for a tab's last edits: the page's edits arrive before its answer.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void OnFlushed(TabId tab)
    {
        if (this._flushes.TryGetValue(tab, out TaskCompletionSource? flushed))
        {
            flushed.TrySetResult();
        }
    }

    /// <summary>
    /// Forgets every tab the page held, after the page loaded again, and ends every wait.
    /// </summary>
    public void Forget()
    {
        this._held.Clear();
        foreach (TaskCompletionSource flushed in this._flushes.Values)
        {
            flushed.TrySetResult();
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets whether a tab is still the one presented last, after the page took its text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when no other tab was presented after it.</returns>
    private bool IsNewest(TabId tab)
    {
        return this._newest == tab;
    }

    #endregion Private Methods
}
