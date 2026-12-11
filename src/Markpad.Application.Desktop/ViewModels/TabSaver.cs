namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Saves a tab, asking where when it has no file or its file is gone (PRD SAVE-1, SAVE-8).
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

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabSaver"/> class.
    /// </summary>
    /// <param name="workspace">Holds the tabs and saves them.</param>
    /// <param name="window">Asks where to save.</param>
    public TabSaver(IWorkspace workspace, IWindowServices window)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(window);
        this._workspace = workspace;
        this._window = window;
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
        return target is DocumentPath chosen
            ? await this._workspace.SaveAsAsync(tab.Id, chosen).ConfigureAwait(true)
            : null;
    }

    #endregion Public Methods
}
