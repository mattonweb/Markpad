namespace Markpad.Application.Desktop.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The notice bar: one message at a time, and Reload and Keep Mine when the selected tab's file changed on disk while
/// it had unsaved changes (PRD SAVE-5).
/// </summary>
internal sealed partial class NoticeBarViewModel : ObservableObject
{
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
        this.Message = message;
        this.OffersReload = offersReload && message.Length > 0;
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
        this.Show(string.Empty);
    }

    #endregion Private Methods
}
