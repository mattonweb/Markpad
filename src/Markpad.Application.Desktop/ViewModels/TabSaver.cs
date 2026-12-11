namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Saves a tab, asking where when it has no file or its file is gone (PRD SAVE-1, SAVE-8). Save As to a file of
/// another kind shows the tab as that file opens, so a tab saved as <c>.yaml</c> shows as YAML (PRD PLAIN-6).
/// </summary>
internal sealed class TabSaver
{
    /// <summary>
    /// Holds the tabs and saves them.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// Asks where to save.
    /// </summary>
    private readonly IWindowServices _window;

    /// <summary>
    /// Holds the <c>openMode</c> setting, the mode a tab saved as Markdown shows in.
    /// </summary>
    private readonly ISettingsStore _settings;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabSaver"/> class.
    /// </summary>
    /// <param name="workspace">Holds the tabs and saves them.</param>
    /// <param name="window">Asks where to save.</param>
    /// <param name="settings">Holds the <c>openMode</c> setting.</param>
    public TabSaver(IWorkspace workspace, IWindowServices window, ISettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(settings);
        this._workspace = workspace;
        this._window = window;
        this._settings = settings;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Saves a tab to its file, or asks where when it has none or its file is gone.
    /// </summary>
    /// <param name="tab">The tab, with the page's last edits applied.</param>
    /// <param name="untitledName">What the tab is called while untitled, suggested as the file's name.</param>
    /// <returns>How the save went, or <see langword="null"/> when the user cancelled.</returns>
    public async Task<TabSaveOutcome?> SaveAsync(TabSnapshot tab, string untitledName)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (tab.Path is null || tab.Disk == DiskState.Missing)
        {
            return await this.SaveAsAsync(tab, untitledName).ConfigureAwait(true);
        }

        TabSaveOutcome outcome = await this._workspace.SaveAsync(tab.Id).ConfigureAwait(true);
        return outcome.Status == TabSaveStatus.NeedsPath
            ? await this.SaveAsAsync(tab, untitledName).ConfigureAwait(true)
            : outcome;
    }

    /// <summary>
    /// Asks where to save a tab, and saves it there.
    /// </summary>
    /// <param name="tab">The tab, with the page's last edits applied.</param>
    /// <param name="untitledName">What the tab is called while untitled, suggested as the file's name.</param>
    /// <returns>How the save went, or <see langword="null"/> when the user cancelled.</returns>
    public async Task<TabSaveOutcome?> SaveAsAsync(TabSnapshot tab, string untitledName)
    {
        ArgumentNullException.ThrowIfNull(tab);
        string extension = tab.Mode switch
        {
            TabMode.PlainText => ".txt",
            TabMode.Yaml => ".yaml",
            TabMode.Toml => ".toml",
            _ => ".md",
        };
        string name = tab.Path is DocumentPath path ? Path.GetFileName(path.Value) : untitledName + extension;
        string? folder = tab.Path is DocumentPath current ? Path.GetDirectoryName(current.Value) : null;
        DocumentPath? target = await this._window.PickSaveTargetAsync(name, folder).ConfigureAwait(true);
        if (target is not DocumentPath chosen)
        {
            return null;
        }

        TabSaveOutcome outcome = await this._workspace.SaveAsAsync(tab.Id, chosen).ConfigureAwait(true);
        if (outcome.Status != TabSaveStatus.Saved || outcome.Tab is not TabSnapshot saved)
        {
            return outcome;
        }

        return new TabSaveOutcome { Status = outcome.Status, Tab = this.ShowAsSaved(tab, saved) };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Switches a tab saved under a new file to the mode that file's kind shows in, when it differs.
    /// </summary>
    /// <param name="before">The tab before Save As.</param>
    /// <param name="saved">The tab once saved.</param>
    /// <returns>The tab's latest snapshot.</returns>
    private TabSnapshot ShowAsSaved(TabSnapshot before, TabSnapshot saved)
    {
        TabMode markdownMode = DocumentKinds.MarkdownModeOf(this._settings.Current.OpenMode);
        string newPath = saved.Path?.Value ?? string.Empty;
        TabMode mode = DocumentKinds.SavedAsModeOf(saved.Mode, before.Path?.Value, newPath, markdownMode);
        if (mode == saved.Mode)
        {
            return saved;
        }

        this._workspace.UpdateView(saved.Id, mode, saved.Cursor, saved.ScrollTop);
        return this._workspace.Tabs.FirstOrDefault(tab => tab.Id == saved.Id) ?? saved;
    }

    #endregion Private Methods
}
