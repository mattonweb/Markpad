namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Updates.Contracts;

/// <summary>
/// Updates as the window shows them (PRD UPD-1 to UPD-4): the window menu's Check for updates, the checks Markpad
/// makes by itself when the setting allows, and the notice that offers to restart into a downloaded update. An update
/// the user does not restart for installs when Markpad quits.
/// </summary>
internal sealed partial class UpdatesViewModel
{
    /// <summary>
    /// Finds, downloads and installs updates.
    /// </summary>
    private readonly IAppUpdates _updates;

    /// <summary>
    /// Holds the setting that allows checks Markpad makes by itself.
    /// </summary>
    private readonly ISettingsStore _settings;

    /// <summary>
    /// Shows what a check found, and offers the restart.
    /// </summary>
    private readonly NoticeBarViewModel _notice;

    /// <summary>
    /// Closes the window for the restart.
    /// </summary>
    private readonly IWindowServices _window;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatesViewModel"/> class.
    /// </summary>
    /// <param name="updates">Finds, downloads and installs updates.</param>
    /// <param name="settings">Holds the setting that allows checks Markpad makes by itself.</param>
    /// <param name="notice">Shows what a check found, and offers the restart.</param>
    /// <param name="window">Closes the window for the restart.</param>
    public UpdatesViewModel(
        IAppUpdates updates,
        ISettingsStore settings,
        NoticeBarViewModel notice,
        IWindowServices window)
    {
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(notice);
        ArgumentNullException.ThrowIfNull(window);
        this._updates = updates;
        this._settings = settings;
        this._notice = notice;
        this._window = window;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets a value indicating whether the user chose to restart into the update, so Markpad starts again once it has
    /// installed. A quit the user then cancels, by keeping a tab, leaves it chosen for the next quit.
    /// </summary>
    public bool RestartsAfterQuit { get; private set; }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Checks for an update when the setting allows it, and offers the restart when one is ready. Says nothing
    /// otherwise: Markpad up to date, a copy that was not installed, and a check that failed are all quiet.
    /// </summary>
    /// <returns>A task that completes when the check has finished.</returns>
    public async Task CheckQuietlyAsync()
    {
        if (!this._settings.Current.CheckForUpdates)
        {
            return;
        }

        await this.OfferReadyAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Checks for an update whatever the setting, and offers the restart when one is ready, saying nothing otherwise:
    /// for <see cref="CheckQuietlyAsync"/>, and for the update another window offered and closed before the user
    /// restarted or dismissed it (PRD TAB-4), which is ready, so the check gives it at once.
    /// </summary>
    /// <returns>A task that completes when the check has finished.</returns>
    public async Task OfferReadyAsync()
    {
        UpdateCheck check = await this._updates.PrepareAsync(CancellationToken.None).ConfigureAwait(true);
        if (check.Status == UpdateStatus.Ready)
        {
            this._notice.ShowUpdate(Notices.UpdateReady(check));
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Checks for an update because the user asked, whatever the setting, and says what the check found.
    /// </summary>
    /// <returns>A task that completes when the notice says what the check found.</returns>
    [RelayCommand]
    private async Task CheckAsync()
    {
        this._notice.Show("Checking for updates…");
        UpdateCheck check = await this._updates.PrepareAsync(CancellationToken.None).ConfigureAwait(true);
        if (check.Status == UpdateStatus.Ready)
        {
            this._notice.Show(string.Empty);
            this._notice.ShowUpdate(Notices.UpdateReady(check));
            return;
        }

        this._notice.Show(Notices.UpdateCheck(check));
    }

    /// <summary>
    /// Quits Markpad as closing its last window does, keeping or asking about unsaved tabs, and has it start again once
    /// the update is installed.
    /// </summary>
    [RelayCommand]
    private void Restart()
    {
        this.RestartsAfterQuit = true;
        this._window.Quit();
    }

    #endregion Private Methods
}
