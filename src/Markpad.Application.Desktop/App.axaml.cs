namespace Markpad.Application.Desktop;

using System;
using System.Collections.Immutable;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Application.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Avalonia application: it opens the first window, applies the theme and keeps applying it as the settings
/// change, and starts the session: the tabs kept at the last quit, then the files named on the command line, then
/// those a later start hands over, which open in the window used last. <see cref="WindowSet"/> opens and closes the
/// windows.
/// </summary>
internal sealed partial class App : Avalonia.Application
{
    #region Properties

    /// <summary>
    /// Gets the app's services, which <see cref="Program"/> builds and disposes; <see langword="null"/> in the XAML
    /// previewer, which shows no window.
    /// </summary>
    public ServiceProvider? Services { get; init; }

    #endregion Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && this.Services is not null)
        {
            desktop.MainWindow = this.OpenWindow(this.Services, desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets Avalonia's theme variant for a theme setting.
    /// </summary>
    /// <param name="theme">The setting.</param>
    /// <returns>The variant; the default follows Windows.</returns>
    private static ThemeVariant VariantFor(ThemeChoice theme)
    {
        return theme switch
        {
            ThemeChoice.Light => ThemeVariant.Light,
            ThemeChoice.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    /// <summary>
    /// Restores the outline and the zoom as the user left them, then the session.
    /// </summary>
    /// <param name="state">The app state.</param>
    /// <param name="window">The window.</param>
    /// <param name="viewModel">The window's view model.</param>
    /// <param name="args">The command line's paths.</param>
    /// <returns>A task that completes when the session has started.</returns>
    private static async Task StartAsync(
        IAppStateStore state,
        MainWindow window,
        MainWindowViewModel viewModel,
        string[] args)
    {
        AppState kept = await state.ReadAsync().ConfigureAwait(true);
        window.ApplyOutline(kept.Outline);
        viewModel.Zoom.Restore(kept.Zoom);
        window.Page.ApplyZoom(kept.Zoom);
        await viewModel.StartAsync(args).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens the files a later start handed over, once the session has started, in the window used last, and brings
    /// that window to the front (PRD OPEN-4, OPEN-6).
    /// </summary>
    /// <param name="started">The session's start.</param>
    /// <param name="windows">Markpad's windows.</param>
    /// <param name="paths">The files, as full paths.</param>
    /// <returns>A task that completes when they are open.</returns>
    [SupportedOSPlatform("windows")]
    private static async Task OpenRequestedAsync(
        Task started,
        WindowSet windows,
        ImmutableArray<RequestedPath> paths)
    {
        await started.ConfigureAwait(true);
        if (windows.LastUsed is not { } window || window.DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
        foreach (RequestedPath path in paths)
        {
            await viewModel.Commands.OpenPathAsync(path.Value).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Takes the files later starts hand over, and asks Windows to restart Markpad after an update or a restart of
    /// Windows (PRD OPEN-4, SESS-1).
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="started">The session's start, which handed-over files wait for.</param>
    /// <param name="windows">Markpad's windows.</param>
    [SupportedOSPlatform("windows")]
    private static void JoinWindows(ServiceProvider services, Task started, WindowSet windows)
    {
        IInstanceChannel channel = services.GetRequiredService<IInstanceChannel>();
        channel.Requested += (_, e) => Dispatcher.UIThread.Post(
            () => _ = OpenRequestedAsync(started, windows, e.Paths));
        channel.Listen();
        services.GetRequiredService<IApplicationRestart>().Register();
    }

    /// <summary>
    /// Checks for updates a short while after the window opens, so the check never slows the start, then once a day,
    /// in the window used last; and has a downloaded update installed when Markpad quits, starting it again if the
    /// user chose to in any window (PRD UPD-1, UPD-3, UPD-4).
    /// </summary>
    /// <param name="updates">Finds, downloads and installs updates.</param>
    /// <param name="windows">Markpad's windows.</param>
    /// <param name="desktop">The app's lifetime, which says when Markpad quits.</param>
    private static void KeepUpdated(
        IAppUpdates updates,
        WindowSet windows,
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        DispatcherTimer daily = new DispatcherTimer { Interval = TimeSpan.FromDays(1) };
        daily.Tick += (_, _) => _ = windows.CheckForUpdatesAsync();
        _ = DispatcherTimer.RunOnce(
            () =>
            {
                _ = windows.CheckForUpdatesAsync();
                daily.Start();
            },
            TimeSpan.FromSeconds(10));
        desktop.Exit += (_, _) => updates.InstallAtExit(windows.RestartsAfterQuit);
    }

    /// <summary>
    /// Opens the first window, applies the settings, starts the session, and keeps Markpad updated.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="desktop">The app's lifetime, with the command line's paths.</param>
    /// <returns>The window.</returns>
    private MainWindow OpenWindow(ServiceProvider services, IClassicDesktopStyleApplicationLifetime desktop)
    {
        string[] args = desktop.Args ?? [];
        ISettingsStore settings = services.GetRequiredService<ISettingsStore>();
        SettingsLoad load = settings.Load();
        this.RequestedThemeVariant = VariantFor(load.Settings.Theme);
        _ = services.GetRequiredService<DocumentMapper>().WarmUpAsync();
        WindowSet windows = new WindowSet(services);
        MainWindow window = windows.Open();
        MainWindowViewModel viewModel = OpenWindows.ViewModelOf(window);
        viewModel.NoticeBar.ShowUntilDismissed(Notices.Settings(load));
        settings.Changed += (_, _) => Dispatcher.UIThread.Post(
            () => this.RequestedThemeVariant = VariantFor(settings.Current.Theme));
        Task started = StartAsync(services.GetRequiredService<IAppStateStore>(), window, viewModel, args);
        if (OperatingSystem.IsWindows())
        {
            JoinWindows(services, started, windows);
        }

        KeepUpdated(services.GetRequiredService<IAppUpdates>(), windows, desktop);
        return window;
    }

    #endregion Private Methods
}
