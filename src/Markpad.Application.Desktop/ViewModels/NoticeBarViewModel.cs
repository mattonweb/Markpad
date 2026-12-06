namespace Markpad.Application.Desktop.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The notice bar: one message at a time, with Reload and Keep Mine when the selected tab's file changed on disk while
/// it had unsaved changes (PRD SAVE-5), and Restart to update when an update is ready (PRD UPD-3).
/// </summary>
internal sealed partial class NoticeBarViewModel : ObservableObject
{
    /// <summary>
    /// A message the bar falls back to until it is dismissed, such as the settings Markpad ignored; empty for none.
    /// </summary>
    private string _lasting = string.Empty;

    /// <summary>
    /// Whether the lasting message is an update's, which offers Restart to update.
    /// </summary>
    private bool _lastingOffersRestart;

    #region Properties

    /// <summary>
    /// Gets the message, or an empty string when the bar is hidden. CommunityToolkit.Mvvm's source generator requires
    /// the partial property, as for the other observable property here.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    public partial string Message { get; private set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the bar shows.
    /// </summary>
    public bool IsVisible => this.Message.Length > 0;

    /// <summary>
    /// Gets a value indicating whether the bar offers Reload and Keep Mine.
    /// </summary>
    [ObservableProperty]
    public partial bool OffersReload { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the bar offers Restart to update.
    /// </summary>
    [ObservableProperty]
    public partial bool OffersRestart { get; private set; }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Shows a message, or hides the bar for an empty one.
    /// </summary>
    /// <param name="message">The message.</param>
    public void Show(string message)
    {
        this.Show(message, offersReload: false);
    }

    /// <summary>
    /// Shows a message, with Reload and Keep Mine when the selected tab's file changed under unsaved changes.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="offersReload">Whether to offer Reload and Keep Mine.</param>
    public void Show(string message, bool offersReload)
    {
        ArgumentNullException.ThrowIfNull(message);
        this.Message = message.Length > 0 ? message : this._lasting;
        this.OffersReload = offersReload && message.Length > 0;
        this.OffersRestart = message.Length == 0 && this._lastingOffersRestart;
    }

    /// <summary>
    /// Shows a message that stays until the user dismisses it: another message replaces it for a while, and hiding
    /// that one shows it again.
    /// </summary>
    /// <param name="message">The message.</param>
    public void ShowUntilDismissed(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        this._lasting = message;
        this._lastingOffersRestart = false;
        this.Show(message);
    }

    /// <summary>
    /// Shows that an update is ready, with Restart to update, until the user dismisses it. A message showing for a
    /// while, such as a file that changed on disk, stays until it goes, and the update's shows after it.
    /// </summary>
    /// <param name="message">The message.</param>
    public void ShowUpdate(string message)
    {
        ArgumentException.ThrowIfNullOrEmpty(message);
        bool showingAWhile = this.Message.Length > 0 && this.Message != this._lasting;
        this._lasting = message;
        this._lastingOffersRestart = true;
        if (!showingAWhile)
        {
            this.Show(string.Empty);
        }
    }

    /// <summary>
    /// Shows what a tab's disk state means, with Reload and Keep Mine when its file changed under unsaved changes.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void ShowDisk(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this.Show(Notices.Disk(tab), tab.Disk == DiskState.ChangedOnDisk);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Hides the bar.
    /// </summary>
    [RelayCommand]
    private void Dismiss()
    {
        this._lasting = string.Empty;
        this._lastingOffersRestart = false;
        this.Show(string.Empty);
    }

    #endregion Private Methods
}
