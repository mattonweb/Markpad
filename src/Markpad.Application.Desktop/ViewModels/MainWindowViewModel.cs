namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// A window's state: its tab strip, the selected tab's outline, the notice bar, and the commands. The workspace holds
/// every tab's text, whichever window shows it; this routes page messages to it and decides nothing about a document.
/// </summary>
internal sealed class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// Holds the tabs and their text.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// The window's services, the page, and what acts on them.
    /// </summary>
    private readonly WindowParts _parts;

    /// <summary>
    /// The recent-files list, read at start.
    /// </summary>
    private readonly IRecentFiles _recent;

    /// <summary>
    /// The selected tab's links, from its render or its newest Live Preview map, which the page reports by address.
    /// </summary>
    private DocumentLink[] _links = [];

    /// <summary>
    /// Whether the start has restored the session, so an empty window means there is nothing open rather than
    /// nothing restored yet.
    /// </summary>
    private bool _started;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="workspace">Holds the tabs and their text.</param>
    /// <param name="recent">The recent files, which the start screen shows.</param>
    /// <param name="documents">Render, map and export documents, and save their pasted images.</param>
    /// <param name="page">The document page.</param>
    /// <param name="window">The window's dialogs and Windows' handlers.</param>
    /// <param name="shell">The settings file and Windows' file associations, for the window's menu.</param>
    public MainWindowViewModel(
        IWorkspace workspace,
        IRecentFiles recent,
        DocumentServices documents,
        IDocumentPage page,
        IWindowServices window,
        ShellServices shell)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(page);
        this._workspace = workspace;
        this._recent = recent;
        this.NoticeBar = new NoticeBarViewModel(window.LaunchAsync);
        this.Start = new StartViewModel(recent);
        this.Outline = new OutlineViewModel(
            this.Reveal,
            heading => documents.HeadingLinks.Write(this.TabStrip.SelectedLocation, heading),
            window.CopyTextAsync);
        this.StatusBar = new StatusBarViewModel(this.TabStrip, workspace.ChangeFormat);
        TabPresenter presenter = new TabPresenter(page, documents.Renderer, documents.Settings);
        this._parts = new WindowParts
        {
            Window = window,
            Presenter = presenter,
            Preview = new LivePreviewPresenter(
                page,
                documents.Mapper,
                this.FindShown,
                this.OnMapped,
                presenter.PageModeOf),
            Saver = new TabSaver(workspace, window, documents.Settings),
            Links = new LinkFollower(window, this.OpenLinkedFileAsync, this.Reveal),
            Previews = new LinkPreviewer(page, () => this._links, this.TabStrip, documents.Notes, documents.Renderer),
            Syntax = new SyntaxPresenter(this.TabStrip, page, documents.Syntax, this.StatusBar.ShowProblems),
            Exporter = documents.Exporter,
            Settings = documents.Settings,
        };
        WindowBars bars = new WindowBars { Tabs = this.TabStrip, Notice = this.NoticeBar };
        this.Formatting =
            new FormattingViewModel(page, bars, window.PickImageAsync, documents.Attachments, documents.Converter);
        this.Commands = new TabCommandsViewModel(workspace, this._parts, bars, this.ShowAsync);
        this.Printing = new PrintViewModel(workspace, this._parts, bars, page, documents.Renderer);
        this.Folder = new FolderViewModel(this.TabStrip, documents.Folders, this.Commands.OpenDocumentAsync);
        this.TabList = new TabListViewModel(this.TabStrip, this.Commands.CloseTabCommand.ExecuteAsync);
        this.Menu = new AppMenuViewModel(documents.Settings, shell, this._parts.Window, this.NoticeBar, this.Commands);
        this.TabStrip.SelectionChanged += this.OnSelectionChanged;
        this.TabStrip.Reordered += (_, _) =>
            this._workspace.Arrange(this.TabStrip.Order, this.TabStrip.SelectedTab?.Id);
        this.TabStrip.PropertyChanged += (_, e) => this.OnTabStripChanged(e.PropertyName);
        page.MessageReceived += this.OnPageMessage;
        _ = new DiskNotices(workspace, this.Commands, bars);
        _ = new EncodingReopener(workspace, this._parts.Presenter, this.Commands, bars, this.StatusBar);
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the tab strip.
    /// </summary>
    public TabStripViewModel TabStrip { get; } = new TabStripViewModel();

    /// <summary>
    /// Gets the notice bar.
    /// </summary>
    public NoticeBarViewModel NoticeBar { get; }

    /// <summary>
    /// Gets the status bar under the page.
    /// </summary>
    public StatusBarViewModel StatusBar { get; }

    /// <summary>
    /// Gets the selected tab's outline.
    /// </summary>
    public OutlineViewModel Outline { get; }

    /// <summary>
    /// Gets the formatting toolbar.
    /// </summary>
    public FormattingViewModel Formatting { get; }

    /// <summary>
    /// Gets the commands that act on files and tabs.
    /// </summary>
    public TabCommandsViewModel Commands { get; }

    /// <summary>
    /// Gets the commands that print the selected tab, export it as PDF and copy it as rich text.
    /// </summary>
    public PrintViewModel Printing { get; }

    /// <summary>
    /// Gets the document's zoom.
    /// </summary>
    public ZoomViewModel Zoom { get; } = new ZoomViewModel();

    /// <summary>
    /// Gets the folder list, which the document bar's folders show in place of the page.
    /// </summary>
    public FolderViewModel Folder { get; }

    /// <summary>
    /// Gets the tab list behind the title bar's chevron: every open tab, and Close all.
    /// </summary>
    public TabListViewModel TabList { get; }

    /// <summary>
    /// Gets the window's menu: settings and Windows' default apps.
    /// </summary>
    public AppMenuViewModel Menu { get; }

    /// <summary>
    /// Gets the start screen.
    /// </summary>
    public StartViewModel Start { get; }

    /// <summary>
    /// Gets a value indicating whether the window shows the start screen: once the session is restored, whenever no
    /// tab is open.
    /// </summary>
    public bool ShowsStartScreen => this._started && !this.TabStrip.HasTabs;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Restores the tabs kept at the last quit, then opens the files named on the command line (PRD SESS-1).
    /// </summary>
    /// <param name="paths">The command line's paths, full or relative to the current folder.</param>
    /// <returns>A task that completes when the selected tab is shown.</returns>
    public async Task StartAsync(string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        await this._recent.LoadAsync().ConfigureAwait(true);
        TabId? selected = await this._workspace.RestoreAsync().ConfigureAwait(true);
        foreach (TabSnapshot tab in this._workspace.Tabs)
        {
            this.TabStrip.Add(tab);
        }

        this.TabStrip.SelectedTab = selected is TabId id ? this.TabStrip.Find(id) : this.TabStrip.Tabs.LastOrDefault();
        foreach (string path in paths)
        {
            await this.Commands.OpenPathAsync(path).ConfigureAwait(true);
        }

        this._started = true;
        this.OnPropertyChanged(nameof(this.ShowsStartScreen));
    }

    /// <summary>
    /// Keeps every tab for the next start: the selected tab's last edits, the tab order, and the session store's
    /// pending writes. Quitting never asks about unsaved work (PRD SESS-1, SAVE-4), unless the session is not kept,
    /// when it asks about each unsaved tab first (PRD SESS-8).
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the app may quit; <see langword="false"/> when the user chose Cancel.
    /// </returns>
    public async Task<bool> QuitAsync()
    {
        if (!this._workspace.KeepsSession && !await this.Commands.ConfirmQuitAsync().ConfigureAwait(true))
        {
            return false;
        }

        if (this.TabStrip.SelectedTab is { } tab)
        {
            await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        }

        this._workspace.Arrange(this.TabStrip.Order, this.TabStrip.SelectedTab?.Id);
        await this._workspace.FlushAsync().ConfigureAwait(true);
        return true;
    }

    /// <summary>
    /// Shows the selected tab again from its text, after the page loaded again and lost every tab, or after the
    /// settings changed how tabs show.
    /// </summary>
    public void Refresh()
    {
        this._parts.Presenter.Forget();
        this._parts.Preview.Forget();
        if (this.TabStrip.SelectedTab is { } tab)
        {
            _ = this.ShowAsync(tab);
        }
    }

    /// <summary>
    /// Shows a tab another window let go, at a place in the strip, selected, with its undo history (PRD TAB-4).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="place">Its place in the strip.</param>
    public void Adopt(MovedTab tab, int place)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this._parts.Presenter.KeepHistory(tab.Snapshot.Id, tab.History);
        TabViewModel item = this.TabStrip.Find(tab.Snapshot.Id) ?? this.TabStrip.Add(tab.Snapshot, tab.UntitledNumber);
        this.TabStrip.Move(item, place);
        this.TabStrip.SelectedTab = item;
        this._started = true;
        this.OnPropertyChanged(nameof(this.ShowsStartScreen));
    }

    /// <summary>
    /// Lets a tab go to another window, open: its last edits and its undo history leave the page, which forgets it.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The tab, with its history, or <see langword="null"/> when it closed meanwhile.</returns>
    public async Task<MovedTab?> ReleaseAsync(TabViewModel tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        EditHistory? history = await this._parts.Presenter.ReleaseAsync(tab.Id).ConfigureAwait(true);
        this.TabStrip.Remove(tab);
        return this.Find(tab.Id) is { } snapshot
            ? new MovedTab { Snapshot = snapshot, UntitledNumber = tab.UntitledNumber, History = history }
            : null;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Shows or hides the start screen as the last tab closes or the first one opens.
    /// </summary>
    /// <param name="property">The tab strip's property that changed.</param>
    private void OnTabStripChanged(string? property)
    {
        if (property == nameof(TabStripViewModel.HasTabs))
        {
            this.OnPropertyChanged(nameof(this.ShowsStartScreen));
        }
    }

    /// <summary>
    /// Shows a newly selected tab, or clears the window when the last tab closed.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="tab">The selected tab.</param>
    private void OnSelectionChanged(object? sender, TabViewModel? tab)
    {
        this._workspace.Arrange(this.TabStrip.Order, tab?.Id);
        if (tab is not null)
        {
            _ = this.ShowAsync(tab);
            return;
        }

        this._links = [];
        this.NoticeBar.Show(string.Empty);
        this.Outline.Show([]);
    }

    /// <summary>
    /// Shows a tab: loads a restored tab's text the first time, then hands it to the page.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has it.</returns>
    private async Task ShowAsync(TabViewModel tab)
    {
        TabSnapshot? snapshot = this.Find(tab.Id);
        if (snapshot is not null && snapshot.Text is null)
        {
            snapshot = await this._workspace.LoadAsync(tab.Id).ConfigureAwait(true);
        }

        if (snapshot is null || this.TabStrip.SelectedTab != tab)
        {
            return;
        }

        tab.Update(snapshot);
        RenderedDocument? shown = await this._parts.Presenter.PresentAsync(snapshot).ConfigureAwait(true);
        if (this.TabStrip.SelectedTab != tab)
        {
            return;
        }

        this._links = shown?.Links ?? [];
        PageMode mode = this._parts.Presenter.PageModeOf(snapshot);
        this.NoticeBar.Show(Notices.Shown(snapshot, mode, shown?.Outcome), snapshot.Disk == DiskState.ChangedOnDisk);
        this.Outline.Show(shown?.Outline ?? []);
        this._parts.Links.Show(snapshot.Path, shown?.Outline ?? [], shown?.Blocks ?? []);
        if (mode == PageMode.LivePreview)
        {
            // The page drops a tab's map when it takes the tab's text again or switches its mode.
            this._parts.Preview.Forget();
            await this._parts.Preview.MapNowAsync(tab.Id).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Takes the selected tab's newest Live Preview map, which the page now has: its outline and links, and a notice
    /// when Markdig refused the text.
    /// </summary>
    /// <param name="tab">The tab the map is for.</param>
    /// <param name="map">The map.</param>
    private void OnMapped(TabId tab, LivePreviewMap map)
    {
        if (this.FindShown(tab) is not { } snapshot)
        {
            return;
        }

        this._links = map.Links;
        this.Outline.Refresh(map.Outline);
        this._parts.Links.Show(snapshot.Path, map.Outline, map.Blocks);
        if (map.Outcome == RenderOutcome.NestedTooDeeply)
        {
            this.NoticeBar.Show(Notices.Shown(snapshot, PageMode.LivePreview, map.Outcome));
        }
    }

    /// <summary>
    /// Opens a Markdown file a link in the page points to, in a tab of its own (PRD NAV-3).
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>A task that completes when the tab is shown or the notice says why not.</returns>
    private async Task OpenLinkedFileAsync(FilePath path)
    {
        await this.Commands.OpenDocumentAsync(new DocumentPath(path.Value)).ConfigureAwait(true);
    }

    /// <summary>
    /// Finds a tab's latest snapshot.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The snapshot, or <see langword="null"/> once the tab is closed.</returns>
    private TabSnapshot? Find(TabId tab)
    {
        return this._workspace.Tabs.FirstOrDefault(snapshot => snapshot.Id == tab);
    }

    /// <summary>
    /// Finds a tab's latest snapshot while it is the selected tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The snapshot, or <see langword="null"/> when another tab is selected or the tab is closed.</returns>
    private TabSnapshot? FindShown(TabId tab)
    {
        return this.TabStrip.SelectedTab?.Id == tab ? this.Find(tab) : null;
    }

    /// <summary>
    /// Scrolls the selected tab to an outline heading the user chose.
    /// </summary>
    /// <param name="position">The heading's offset.</param>
    private void Reveal(SourceOffset position)
    {
        if (this.TabStrip.SelectedTab is { } tab)
        {
            _ = this._parts.Presenter.RevealAsync(tab.Id, position);
        }
    }

    /// <summary>
    /// Applies a batch of the page's edits. A batch made against the wrong version gives the page the workspace's
    /// text again (docs/SDD.md section 5.3).
    /// </summary>
    /// <param name="edits">The edits.</param>
    private void ApplyEdits(EditsSent edits)
    {
        EditOutcome outcome = this._workspace.Edit(edits.Tab, edits.BaseVersion, edits.Changes);
        if (outcome.Status == EditStatus.Resync && outcome.Tab is { } replaced)
        {
            _ = this.Commands.ShowReplacedAsync(replaced);
            return;
        }

        if (outcome.Tab is { } tab)
        {
            this.TabStrip.Update(tab);
            this._parts.Preview.Schedule(tab.Id);
        }
    }

    /// <summary>
    /// Routes a message from the page.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        switch (message)
        {
            case EditsSent edits:
                this.ApplyEdits(edits);
                break;
            case Flushed flushed:
                this._parts.Presenter.OnFlushed(flushed);
                break;
            case ViewStateReported view when this.Find(view.Tab) is { } tab:
                this._workspace.UpdateView(view.Tab, tab.Mode, view.Cursor, view.ScrollTop);
                break;
            case LinkActivated link:
                _ = this.FollowLinkAsync(this._parts.Previews.LinksFor(link), link.Address);
                break;
            case VisibleRange range:
                this.Outline.FollowView(range.From);
                this._parts.Preview.OnVisibleRange(range.Tab, range.From, range.To);
                break;
            case MapRequested request:
                _ = this._parts.Preview.MapNowAsync(request.Tab);
                break;
            case ImageInserted or FilesDropped or HtmlPasted or ImagePickRequested:
                _ = this.Formatting.PasteAsync(message);
                break;
            case BlockReported block:
                this.Formatting.ShowBlock(block);
                break;
            case StatusReported status:
                this.StatusBar.Show(status);
                break;
            case ShortcutPressed shortcut:
                ShortcutRunner.Run(this, shortcut.Command);
                break;
            case PageRestarted:
                this.Refresh();
                break;
        }
    }

    /// <summary>
    /// Follows a link the page reported, as the selected tab's render or the linked note's preview resolved it.
    /// </summary>
    /// <param name="links">The links it is found among.</param>
    /// <param name="address">The link's address.</param>
    /// <returns>A task that completes when the link has been followed or refused.</returns>
    private async Task FollowLinkAsync(DocumentLink[] links, LinkAddress address)
    {
        string notice = await this._parts.Links.FollowAsync(links, address).ConfigureAwait(true);
        if (notice.Length > 0)
        {
            this.NoticeBar.Show(notice);
        }
    }

    #endregion Private Methods
}
