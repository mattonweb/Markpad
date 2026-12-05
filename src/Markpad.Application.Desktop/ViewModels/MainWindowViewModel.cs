namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The main window's state: the tab strip, the selected tab's outline, the notice bar, and the commands. The
/// workspace holds every tab's text; this routes page messages to it and decides nothing about a document.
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
    /// The selected tab's render, whose links the page reports, or <see langword="null"/>.
    /// </summary>
    private RenderedDocument? _shown;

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
    /// <param name="renderer">Renders documents.</param>
    /// <param name="exporter">Exports the selected tab to HTML.</param>
    /// <param name="page">The document page.</param>
    /// <param name="window">The window's dialogs and Windows' handlers.</param>
    public MainWindowViewModel(
        IWorkspace workspace,
        IRecentFiles recent,
        DocumentRenderer renderer,
        DocumentExporter exporter,
        IDocumentPage page,
        IWindowServices window)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(page);
        this._workspace = workspace;
        this._recent = recent;
        this.Start = new StartViewModel(recent);
        this._parts = new WindowParts
        {
            Window = window,
            Presenter = new TabPresenter(page, renderer),
            Saver = new TabSaver(workspace, window),
            Links = new LinkFollower(window, this.OpenLinkedFileAsync),
            Exporter = exporter,
        };
        this.Outline = new OutlineViewModel(this.Reveal);
        this.Commands = new TabCommandsViewModel(
            workspace,
            this._parts,
            new WindowBars { Tabs = this.TabStrip, Notice = this.NoticeBar },
            this.ShowAsync);
        this.TabStrip.SelectionChanged += this.OnSelectionChanged;
        this.TabStrip.PropertyChanged += (_, e) => this.OnTabStripChanged(e.PropertyName);
        page.MessageReceived += this.OnPageMessage;
        this._workspace.Noticed += this.OnWorkspaceNotice;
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
    public NoticeBarViewModel NoticeBar { get; } = new NoticeBarViewModel();

    /// <summary>
    /// Gets the selected tab's outline.
    /// </summary>
    public OutlineViewModel Outline { get; }

    /// <summary>
    /// Gets the commands that act on files and tabs.
    /// </summary>
    public TabCommandsViewModel Commands { get; }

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
            this.TabStrip.Tabs.Add(new TabViewModel(tab));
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
    /// pending writes. Quitting never asks about unsaved work (PRD SESS-1, SAVE-4).
    /// </summary>
    /// <returns>A task that completes when everything is written.</returns>
    public async Task QuitAsync()
    {
        if (this.TabStrip.SelectedTab is { } tab)
        {
            await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        }

        this._workspace.Arrange(this.TabStrip.Order, this.TabStrip.SelectedTab?.Id);
        await this._workspace.FlushAsync().ConfigureAwait(true);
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

        this._shown = null;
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

        this._shown = shown;
        this.NoticeBar.Show(Notices.Shown(snapshot, this._shown), snapshot.Disk == DiskState.ChangedOnDisk);
        this.Outline.Show(this._shown?.Outline ?? []);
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
                this._parts.Presenter.OnFlushed(flushed.Tab);
                break;
            case ViewStateReported view when this.Find(view.Tab) is { } tab:
                this._workspace.UpdateView(view.Tab, tab.Mode, view.Cursor, view.ScrollTop);
                break;
            case LinkActivated link:
                _ = this.FollowLinkAsync(link.Address);
                break;
            case VisibleRange range:
                this.Outline.FollowView(range.From);
                break;
            case ShortcutPressed shortcut:
                this.RunShortcut(shortcut.Command);
                break;
            case PageRestarted:
                this.OnPageRestarted();
                break;
        }
    }

    /// <summary>
    /// Runs an app command the page forwarded, because the page had the keyboard focus when it was pressed.
    /// </summary>
    /// <param name="command">The command.</param>
    private void RunShortcut(ShortcutCommand command)
    {
        IRelayCommand action = command switch
        {
            ShortcutCommand.Save => this.Commands.SaveCommand,
            ShortcutCommand.SaveAs => this.Commands.SaveAsCommand,
            ShortcutCommand.NewTab => this.Commands.NewTabCommand,
            ShortcutCommand.CloseTab => this.Commands.CloseTabCommand,
            ShortcutCommand.NextTab => this.TabStrip.NextTabCommand,
            ShortcutCommand.PreviousTab => this.TabStrip.PreviousTabCommand,
            ShortcutCommand.ToggleMode => this.Commands.ToggleModeCommand,
            _ => this.Commands.OpenFileCommand,
        };
        if (action.CanExecute(null))
        {
            action.Execute(null);
        }
    }

    /// <summary>
    /// Shows the selected tab again after the page loaded again and lost every tab.
    /// </summary>
    private void OnPageRestarted()
    {
        this._parts.Presenter.Forget();
        if (this.TabStrip.SelectedTab is { } tab)
        {
            _ = this.ShowAsync(tab);
        }
    }

    /// <summary>
    /// Follows a link the page reported, as the selected tab's render resolved it.
    /// </summary>
    /// <param name="address">The link's address.</param>
    /// <returns>A task that completes when the link has been followed or refused.</returns>
    private async Task FollowLinkAsync(LinkAddress address)
    {
        string notice = await this._parts.Links.FollowAsync(this._shown?.Links ?? [], address).ConfigureAwait(true);
        if (notice.Length > 0)
        {
            this.NoticeBar.Show(notice);
        }
    }

    /// <summary>
    /// Hands a change the workspace made to a tab's file to the user-interface thread.
    /// </summary>
    /// <param name="sender">The workspace.</param>
    /// <param name="e">The change.</param>
    private void OnWorkspaceNotice(object? sender, TabNoticeEventArgs e)
    {
        Dispatcher.UIThread.Post(() => _ = this.ApplyNoticeAsync(e));
    }

    /// <summary>
    /// Shows a change the workspace made to a tab after its file changed on disk: the new text after a silent reload,
    /// or the bar (PRD SAVE-5).
    /// </summary>
    /// <param name="e">The change.</param>
    /// <returns>A task that completes when the window shows it.</returns>
    private async Task ApplyNoticeAsync(TabNoticeEventArgs e)
    {
        if (e.Kind == NoticeKind.Reloaded)
        {
            await this.Commands.ShowReplacedAsync(e.Tab).ConfigureAwait(true);
            return;
        }

        TabViewModel? item = this.TabStrip.Update(e.Tab);
        if (item is not null && item == this.TabStrip.SelectedTab)
        {
            this.NoticeBar.ShowDisk(e.Tab);
        }
    }

    #endregion Private Methods
}
