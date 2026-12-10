namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Application.Desktop.Services;

/// <summary>
/// The window menu's commands that are not about documents: the settings window, making Markpad the default app,
/// checking for updates, and reporting a problem (PRD UI-2, OPEN-3, UPD-2, QUAL-4).
/// </summary>
internal sealed partial class AppMenuViewModel : ObservableObject
{
    /// <summary>
    /// Holds the settings in effect and saves new ones.
    /// </summary>
    private readonly ISettingsStore _settings;

    /// <summary>
    /// The settings file and Windows' file associations.
    /// </summary>
    private readonly ShellServices _shell;

    /// <summary>
    /// The window's dialogs and Windows' handlers.
    /// </summary>
    private readonly IWindowServices _window;

    /// <summary>
    /// Says when something did not work.
    /// </summary>
    private readonly NoticeBarViewModel _notice;

    /// <summary>
    /// Opens the settings file in a tab.
    /// </summary>
    private readonly TabCommandsViewModel _commands;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AppMenuViewModel"/> class.
    /// </summary>
    /// <param name="settings">Holds the settings in effect and saves new ones.</param>
    /// <param name="shell">The settings file and Windows' file associations.</param>
    /// <param name="window">The window's dialogs and Windows' handlers.</param>
    /// <param name="notice">Says when something did not work.</param>
    /// <param name="commands">Opens the settings file in a tab.</param>
    public AppMenuViewModel(
        ISettingsStore settings,
        ShellServices shell,
        IWindowServices window,
        NoticeBarViewModel notice,
        TabCommandsViewModel commands)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(notice);
        ArgumentNullException.ThrowIfNull(commands);
        this._settings = settings;
        this._shell = shell;
        this._window = window;
        this._notice = notice;
        this._commands = commands;
        this.Updates = new UpdatesViewModel(shell.Updates, settings, notice, window);
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets Check for updates, and the checks Markpad makes by itself.
    /// </summary>
    public UpdatesViewModel Updates { get; }

    /// <summary>
    /// Gets a value indicating whether Markpad can register itself with Windows' Default apps here.
    /// </summary>
    public bool CanMakeDefault => this._shell.Associations is not null;

    #endregion Properties

    #region Private Methods

    /// <summary>
    /// Shows the settings window, and saves what it holds when the user chooses Save. Saved settings take effect at
    /// once, through <see cref="ISettingsStore.Changed"/>.
    /// </summary>
    /// <returns>A task that completes when the window has closed and its choice is carried out.</returns>
    [RelayCommand]
    private async Task OpenSettingsAsync()
    {
        SettingsViewModel editor = new SettingsViewModel(this._settings.Current);
        SettingsChoice choice = await this._window.ShowSettingsAsync(editor).ConfigureAwait(true);
        if (choice == SettingsChoice.EditFile)
        {
            await this.EditSettingsFileAsync().ConfigureAwait(true);
            return;
        }

        AppSettings? chosen = choice == SettingsChoice.Save ? editor.Build() : null;
        if (chosen is not null)
        {
            SettingsSaveStatus status = await this._settings.SaveAsync(chosen).ConfigureAwait(true);
            this._notice.Show(Notices.SettingsSave(status));
        }
    }

    /// <summary>
    /// Opens <c>settings.json</c> in a tab, writing it first, with the settings in effect, when there is none yet.
    /// </summary>
    /// <returns>A task that completes when the tab is shown or the notice says why not.</returns>
    private async Task EditSettingsFileAsync()
    {
        if (!File.Exists(this._shell.SettingsFile.Value))
        {
            await this._settings.SaveAsync(this._settings.Current).ConfigureAwait(true);
        }

        await this._commands.OpenDocumentAsync(this._shell.SettingsFile).ConfigureAwait(true);
    }

    /// <summary>
    /// Registers Markpad with Windows for the current user, then opens Windows' Default apps page at Markpad, where
    /// the user can choose it as the default (PRD OPEN-2, OPEN-3).
    /// </summary>
    /// <returns>A task that completes when the page is open or the notice says why not.</returns>
    [RelayCommand]
    private async Task MakeDefaultAsync()
    {
        IFileAssociations? associations = this._shell.Associations;
        if (!OperatingSystem.IsWindows() || associations is null)
        {
            return;
        }

        if (!associations.Register())
        {
            this._notice.Show("Windows refused to register Markpad, so it cannot be offered as the default app.");
            return;
        }

        if (!await this._window.LaunchAsync(associations.DefaultAppsPage).ConfigureAwait(true))
        {
            this._notice.Show("Markpad is registered, but Windows did not open Default apps. Open it from Settings.");
        }
    }

    /// <summary>
    /// Opens the log folder, so the user can attach the newest log, then a new issue on GitHub with this version and
    /// system filled in (PRD QUAL-4). Markpad sends nothing itself: the user submits the issue, with or without the
    /// log.
    /// </summary>
    /// <returns>A task that completes when both are open or the notice says why not.</returns>
    [RelayCommand]
    private async Task ReportProblemAsync()
    {
        bool folderOpened = await this._window.OpenFolderAsync(this._shell.Logs.Value).ConfigureAwait(true);
        if (!await this._window.LaunchAsync(this._shell.ProblemReport).ConfigureAwait(true))
        {
            this._notice.Show("Markpad could not open your browser. Report the problem on Markpad's GitHub issues.");
            return;
        }

        if (!folderOpened)
        {
            this._notice.Show($"Markpad could not open the log folder. The logs are in {this._shell.Logs.Value}.");
        }
    }

    #endregion Private Methods
}
