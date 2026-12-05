namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The start screen, shown when no tab is open: Open file, New file, and the recent files (PRD OPEN-5).
/// </summary>
internal sealed class StartViewModel : ObservableObject
{
    /// <summary>
    /// The recent-files list the cards show.
    /// </summary>
    private readonly IRecentFiles _recent;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="StartViewModel"/> class.
    /// </summary>
    /// <param name="recent">The recent-files list the cards show.</param>
    public StartViewModel(IRecentFiles recent)
    {
        ArgumentNullException.ThrowIfNull(recent);
        this._recent = recent;
        this._recent.Changed += this.OnRecentChanged;
        this.Refresh();
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the recent files, most recent first.
    /// </summary>
    public ObservableCollection<RecentFileViewModel> RecentFiles { get; } = [];

    /// <summary>
    /// Gets a value indicating whether there are recent files to show.
    /// </summary>
    public bool HasRecentFiles => this.RecentFiles.Count > 0;

    #endregion Properties

    #region Private Methods

    /// <summary>
    /// Hands a change to the list to the user-interface thread; the workspace changes it on any thread.
    /// </summary>
    /// <param name="sender">The list.</param>
    /// <param name="e">Nothing.</param>
    private void OnRecentChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(this.Refresh);
    }

    /// <summary>
    /// Shows the list as it is now.
    /// </summary>
    private void Refresh()
    {
        this.RecentFiles.Clear();
        foreach (DocumentPath path in this._recent.Files)
        {
            this.RecentFiles.Add(new RecentFileViewModel(path));
        }

        this.OnPropertyChanged(nameof(this.HasRecentFiles));
    }

    #endregion Private Methods
}
