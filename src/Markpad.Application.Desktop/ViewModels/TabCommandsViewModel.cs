namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The commands that act on files and tabs: open, new, save, save as, close, switch mode, export, and the notice
/// bar's Reload and Keep Mine. Each flushes the page's last edits to the workspace before it reads a tab's text.
/// </summary>
internal sealed partial class TabCommandsViewModel : ObservableObject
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
    /// The tab strip and the notice bar the commands change.
    /// </summary>
    private readonly WindowBars _bars;

    /// <summary>
    /// Shows the selected tab on the page again.
    /// </summary>
    private readonly Func<TabViewModel, Task> _show;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabCommandsViewModel"/> class.
    /// </summary>
    /// <param name="workspace">Holds the tabs and their text.</param>
    /// <param name="parts">The window's services, the page, and what acts on them.</param>
    /// <param name="bars">The tab strip and the notice bar the commands change.</param>
    /// <param name="show">Shows the selected tab on the page again.</param>
    public TabCommandsViewModel(
        IWorkspace workspace,
        WindowParts parts,
        WindowBars bars,
        Func<TabViewModel, Task> show)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(show);
        this._workspace = workspace;
        this._parts = parts;
        this._bars = bars;
        this._show = show;
        bars.Tabs.SelectionChanged += this.OnSelectionChanged;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Opens a file in a tab, or selects the tab that already shows it (PRD OPEN-6). Markdown opens in the mode the
    /// <c>openMode</c> setting names, with Live Preview shown as Source when the text is too long for it; YAML and TOML
    /// open with their syntax colored; any other text file opens as plain text (PRD OPEN-7, PLAIN-1, PLAIN-6, QUAL-2).
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>A task that completes when the tab is shown or the notice says why not.</returns>
    public async Task OpenDocumentAsync(DocumentPath path)
    {
        TabMode mode = DocumentKinds.OpenModeOf(path.Value, this.MarkdownMode());
        LineEnding firstEnding = NewFileFormats.LineEndingFor(this._parts.Settings.Current);
        OpenOutcome outcome = await this._workspace.OpenAsync(path, mode, firstEnding).ConfigureAwait(true);
        if (outcome.Tab is TabSnapshot tab)
        {
            this._bars.Tabs.Select(tab);
            return;
        }

        this._bars.Notice.Show(Notices.Refusal(path, outcome));
    }

    /// <summary>
    /// Opens a file named on the command line, which may be relative to the current folder.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>A task that completes when the tab is shown or the notice says why not.</returns>
    public async Task OpenPathAsync(string path)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or IOException)
        {
            this._bars.Notice.Show($"Markpad cannot open '{path}': it is not a file path.");
            return;
        }

        await this.OpenDocumentAsync(new DocumentPath(full)).ConfigureAwait(true);
    }

    /// <summary>
    /// Asks about each tab with unsaved changes, as closing it would, before the app quits without keeping the
    /// session (PRD SESS-8). Each tab is selected while it is asked about, so the user sees which one it is.
    /// </summary>
    /// <returns><see langword="true"/> when every such tab was saved or let go; <see langword="false"/> when the
    /// user chose Cancel, and the app keeps running.</returns>
    public async Task<bool> ConfirmQuitAsync()
    {
        if (this._bars.Tabs.SelectedTab is { } selected)
        {
            await this._parts.Presenter.FlushAsync(selected.Id).ConfigureAwait(true);
        }

        TabViewModel[] unsaved = this._bars.Tabs.Tabs.Where(this.IsModified).ToArray();
        foreach (TabViewModel tab in unsaved)
        {
            this._bars.Tabs.SelectedTab = tab;
            if (!await this.ConfirmCloseAsync(tab).ConfigureAwait(true))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Shows a tab again after the workspace replaced its text, if it is selected; otherwise the page gets the new
    /// text when it is.
    /// </summary>
    /// <param name="tab">The tab's new snapshot.</param>
    /// <returns>A task that completes when the page has it.</returns>
    public async Task ShowReplacedAsync(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this._parts.Presenter.Invalidate(tab.Id);
        await this.ShowAgainAsync(tab).ConfigureAwait(true);
    }

    /// <summary>
    /// Flushes the page's last edits to a tab, then asks whether to save them when the tab has unsaved changes and
    /// is not an empty untitled tab (PRD SESS-4). A restored tab never shown loads its kept text first, so Save has
    /// the text to write.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when the tab may lose them, to close or to read its file
    /// again.</returns>
    public async Task<bool> ConfirmCloseAsync(TabViewModel tab)
    {
        await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        TabSnapshot? snapshot = this.Find(tab.Id);
        if (snapshot is not null && snapshot.Modified && snapshot.Text is null)
        {
            snapshot = await this._workspace.LoadAsync(tab.Id).ConfigureAwait(true);
        }

        if (snapshot is null || !snapshot.Modified || (snapshot.Path is null && snapshot.Text?.Value.Length == 0))
        {
            return true;
        }

        SaveChoice choice = await this._parts.Window.AskSaveChangesAsync(tab.Name).ConfigureAwait(true);
        return choice switch
        {
            SaveChoice.DontSave => true,
            SaveChoice.Save => await this.SaveTabAsync(tab, choosePath: false).ConfigureAwait(true),
            _ => false,
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Asks for a file and opens it (PRD OPEN-5).
    /// </summary>
    /// <returns>A task that completes when the tab is shown, or at once when the user cancels.</returns>
    [RelayCommand]
    private async Task OpenFileAsync()
    {
        DocumentLocation? location = await this._parts.Window.PickDocumentAsync().ConfigureAwait(true);
        if (location is DocumentLocation chosen)
        {
            await this.OpenDocumentAsync(new DocumentPath(chosen.Value)).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Opens a file from the start screen's recent files. A file that is gone is refused, and the workspace takes it
    /// off the list.
    /// </summary>
    /// <param name="file">The file's card.</param>
    /// <returns>A task that completes when the tab is shown or the notice says why not.</returns>
    [RelayCommand]
    private async Task OpenRecentAsync(RecentFileViewModel? file)
    {
        if (file is not null)
        {
            await this.OpenDocumentAsync(file.Path).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Opens an empty untitled tab: Markdown in the <c>openMode</c> setting's mode, or plain text, as the
    /// <c>newTabMode</c> setting says (PRD TAB-2), in the format the settings give new files (PRD EDIT-17).
    /// </summary>
    [RelayCommand]
    private void NewTab()
    {
        AppSettings settings = this._parts.Settings.Current;
        TabMode mode = settings.NewTabMode == NewTabMode.Plain ? TabMode.PlainText : this.MarkdownMode();
        this._bars.Tabs.Select(this._workspace.CreateUntitled(mode, NewFileFormats.FormatFor(settings)));
    }

    /// <summary>
    /// Saves the selected tab, asking where when it has no file (PRD SAVE-1).
    /// </summary>
    /// <returns>A task that completes when the tab is saved or the notice says why not.</returns>
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (this._bars.Tabs.SelectedTab is { } tab)
        {
            await this.SaveTabAsync(tab, choosePath: false).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Asks where to save the selected tab, and saves it there (PRD SAVE-1).
    /// </summary>
    /// <returns>A task that completes when the tab is saved or the notice says why not.</returns>
    [RelayCommand]
    private async Task SaveAsAsync()
    {
        if (this._bars.Tabs.SelectedTab is { } tab)
        {
            await this.SaveTabAsync(tab, choosePath: true).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Closes a tab, or the selected one, asking first when it has unsaved changes (PRD SESS-4).
    /// </summary>
    /// <param name="tab">The tab, or <see langword="null"/> for the selected one.</param>
    /// <returns>A task that completes when the tab is closed or the user kept it.</returns>
    [RelayCommand]
    private async Task CloseTabAsync(TabViewModel? tab)
    {
        TabViewModel? closing = tab ?? this._bars.Tabs.SelectedTab;
        if (closing is null || !await this.ConfirmCloseAsync(closing).ConfigureAwait(true))
        {
            return;
        }

        this._workspace.Close(closing.Id);
        this._parts.Preview.Close(closing.Id);
        await this._parts.Presenter.CloseAsync(closing.Id).ConfigureAwait(true);
        this._bars.Tabs.Remove(closing);
    }

    /// <summary>
    /// Switches the selected Markdown tab between Live Preview and Read, as Ctrl+E does. A Source tab goes to Read.
    /// </summary>
    /// <returns>A task that completes when the page shows the new mode.</returns>
    [RelayCommand(CanExecute = nameof(IsMarkdownSelected))]
    private async Task ToggleModeAsync()
    {
        await this.SwitchModeAsync(static mode => mode == TabMode.Read ? TabMode.LivePreview : TabMode.Read)
            .ConfigureAwait(true);
    }

    /// <summary>
    /// Switches the selected Markdown tab between Live Preview and Source, as Ctrl+Shift+E does. A Read tab goes to
    /// Source.
    /// </summary>
    /// <returns>A task that completes when the page shows the new mode.</returns>
    [RelayCommand(CanExecute = nameof(IsMarkdownSelected))]
    private async Task ToggleSourceAsync()
    {
        await this.SwitchModeAsync(static mode => mode == TabMode.Source ? TabMode.LivePreview : TabMode.Source)
            .ConfigureAwait(true);
    }

    /// <summary>
    /// Switches the selected tab between its file's kind (Markdown, YAML or TOML) and plain text, as the status bar's
    /// switch does (PRD PLAIN-2, PLAIN-6). The file is never touched: the tab's mode, which the session keeps across
    /// restarts, says how it is shown.
    /// </summary>
    /// <returns>A task that completes when the page shows the tab the other way.</returns>
    [RelayCommand]
    private async Task SwitchKindAsync()
    {
        string? path = this._bars.Tabs.SelectedTab?.Snapshot.Path?.Value;
        await this.SwitchModeAsync(mode => DocumentKinds.SwitchedFrom(mode, path, this.MarkdownMode()))
            .ConfigureAwait(true);
        this.OnSelectionChanged(this, this._bars.Tabs.SelectedTab);
    }

    /// <summary>
    /// Exports the selected Markdown tab as HTML, asking where and in which form (PRD EXP-1).
    /// </summary>
    /// <returns>A task that completes when the notice says how the export went.</returns>
    [RelayCommand(CanExecute = nameof(IsMarkdownSelected))]
    private async Task ExportHtmlAsync()
    {
        TabSnapshot? snapshot = await this.FlushSelectedAsync().ConfigureAwait(true);
        if (snapshot is null)
        {
            return;
        }

        string? source = snapshot.Path?.Value;
        string untitled = this._bars.Tabs.SelectedTab?.UntitledName ?? "Untitled";
        string name = Path.GetFileNameWithoutExtension(source ?? untitled) + ".html";
        ExportTarget? target = await this._parts.Window
            .PickExportTargetAsync(name, Path.GetDirectoryName(source))
            .ConfigureAwait(true);
        if (target is not null)
        {
            await this._parts.Exporter.ExportAsync(snapshot, target, this._bars.Notice).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Replaces the selected tab's text with its file's new text (PRD SAVE-5).
    /// </summary>
    /// <returns>A task that completes when the page shows the new text.</returns>
    [RelayCommand]
    private async Task ReloadAsync()
    {
        TabId? id = this._bars.Tabs.SelectedTab?.Id;
        TabSnapshot? snapshot = id is TabId tab ? await this._workspace.ReloadAsync(tab).ConfigureAwait(true) : null;
        if (snapshot is not null)
        {
            await this.ShowReplacedAsync(snapshot).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Keeps the selected tab's text after its file changed on disk; the next save overwrites the file (PRD SAVE-5).
    /// </summary>
    [RelayCommand]
    private void KeepMine()
    {
        TabId? id = this._bars.Tabs.SelectedTab?.Id;
        TabSnapshot? snapshot = id is TabId tab ? this._workspace.KeepMine(tab) : null;
        if (snapshot is not null)
        {
            this._bars.Tabs.Update(snapshot);
        }

        this._bars.Notice.Show(string.Empty);
    }

    /// <summary>
    /// Gets whether a Markdown tab is selected, which is what switching mode and exporting need.
    /// </summary>
    /// <returns><see langword="true"/> when the selected tab holds Markdown.</returns>
    private bool IsMarkdownSelected()
    {
        return this._bars.Tabs.SelectedTab is { IsMarkdown: true };
    }

    /// <summary>
    /// Updates which commands can run when another tab is selected.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="tab">The selected tab.</param>
    private void OnSelectionChanged(object? sender, TabViewModel? tab)
    {
        this.ToggleModeCommand.NotifyCanExecuteChanged();
        this.ToggleSourceCommand.NotifyCanExecuteChanged();
        this.ExportHtmlCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Saves a tab once the page has sent its last edits, and shows how it went.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="choosePath">Whether to ask where, as Save As does.</param>
    /// <returns><see langword="true"/> when the tab was saved.</returns>
    private async Task<bool> SaveTabAsync(TabViewModel tab, bool choosePath)
    {
        await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        TabSnapshot? snapshot = this.Find(tab.Id);
        if (snapshot is null)
        {
            return false;
        }

        TabSaveOutcome? outcome = choosePath
            ? await this._parts.Saver.SaveAsAsync(snapshot, tab.UntitledName).ConfigureAwait(true)
            : await this._parts.Saver.SaveAsync(snapshot, tab.UntitledName).ConfigureAwait(true);
        TabSnapshot shown = outcome?.Tab ?? snapshot;
        if (shown.Path == snapshot.Path)
        {
            this._bars.Tabs.Update(shown);
        }
        else
        {
            await this.ShowAgainAsync(shown).ConfigureAwait(true);
        }

        this._bars.Notice.Show(outcome is null ? string.Empty : Notices.Save(tab.Name, outcome.Status));
        return outcome?.Status == TabSaveStatus.Saved;
    }

    /// <summary>
    /// Switches the selected tab's mode once the page has sent its last edits, and shows it in the new mode.
    /// </summary>
    /// <param name="next">Gives the mode to switch to from the tab's mode.</param>
    /// <returns>A task that completes when the page shows the new mode.</returns>
    private async Task SwitchModeAsync(Func<TabMode, TabMode> next)
    {
        TabSnapshot? snapshot = await this.FlushSelectedAsync().ConfigureAwait(true);
        if (snapshot is null)
        {
            return;
        }

        this._workspace.UpdateView(snapshot.Id, next(snapshot.Mode), snapshot.Cursor, snapshot.ScrollTop);
        await this.ShowAgainAsync(this.Find(snapshot.Id)).ConfigureAwait(true);
    }

    /// <summary>
    /// Flushes the page's last edits to the selected tab.
    /// </summary>
    /// <returns>The selected tab's snapshot with them, or <see langword="null"/> when no tab is selected.</returns>
    private async Task<TabSnapshot?> FlushSelectedAsync()
    {
        if (this._bars.Tabs.SelectedTab is not { } tab)
        {
            return null;
        }

        await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        return this.Find(tab.Id);
    }

    /// <summary>
    /// Shows a tab's new snapshot in the strip, and on the page again if it is selected.
    /// </summary>
    /// <param name="tab">The snapshot, or <see langword="null"/> once the tab is closed.</param>
    /// <returns>A task that completes when the page has it.</returns>
    private async Task ShowAgainAsync(TabSnapshot? tab)
    {
        TabViewModel? item = tab is null ? null : this._bars.Tabs.Update(tab);
        if (item is not null && item == this._bars.Tabs.SelectedTab)
        {
            await this._show(item).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Gets the mode a Markdown file or tab opens in: the <c>openMode</c> setting (PRD OPEN-7).
    /// </summary>
    /// <returns>The mode.</returns>
    private TabMode MarkdownMode()
    {
        return DocumentKinds.MarkdownModeOf(this._parts.Settings.Current.OpenMode);
    }

    /// <summary>
    /// Gets whether a tab has unsaved changes.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when its text differs from its file's.</returns>
    private bool IsModified(TabViewModel tab)
    {
        TabSnapshot? snapshot = this.Find(tab.Id);
        return snapshot is not null && snapshot.Modified;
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

    #endregion Private Methods
}
