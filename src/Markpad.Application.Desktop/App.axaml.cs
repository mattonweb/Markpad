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
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Application.Desktop.Views;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Avalonia application: it builds the window and its view model from the services <see cref="Composition"/>
/// registered, applies the settings and keeps applying them as they change, and starts the session: the tabs kept at
/// the last quit, then the files named on the command line, then those a later start hands over.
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
    /// Keeps the outline's layout in the app state each time the user changes it, for the next start.
    /// </summary>
    /// <param name="state">The app state.</param>
    /// <param name="window">The window.</param>
    private static void KeepOutlineLayout(IAppStateStore state, MainWindow window)
    {
        window.OutlineLayoutChanged += (_, _) =>
        {
            OutlineLayout layout = window.OutlineLayout;
            _ = state.UpdateAsync(current => current.WithOutline(layout));
        };
    }

    /// <summary>
    /// Draws the document at each zoom level the user chooses, and keeps it in the app state for the next start.
    /// </summary>
    /// <param name="state">The app state.</param>
    /// <param name="window">The window.</param>
    /// <param name="zoom">The document's zoom.</param>
    private static void KeepZoom(IAppStateStore state, MainWindow window, ZoomViewModel zoom)
    {
        zoom.Changed += (_, _) =>
        {
            ZoomLevel level = zoom.Level;
            window.Page.ApplyZoom(level);
            _ = state.UpdateAsync(current => current.WithZoom(level));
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
    /// Opens the files a later start handed over, once the session has started, and brings the window to the front
    /// (PRD OPEN-4, OPEN-6).
    /// </summary>
    /// <param name="started">The session's start.</param>
    /// <param name="window">The window.</param>
    /// <param name="viewModel">The window's view model.</param>
    /// <param name="paths">The files, as full paths.</param>
    /// <returns>A task that completes when they are open.</returns>
    [SupportedOSPlatform("windows")]
    private static async Task OpenRequestedAsync(
        Task started,
        Window window,
        MainWindowViewModel viewModel,
        ImmutableArray<RequestedPath> paths)
    {
        await started.ConfigureAwait(true);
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
    /// <param name="window">The window.</param>
    /// <param name="viewModel">The window's view model.</param>
    [SupportedOSPlatform("windows")]
    private static void JoinWindows(
        ServiceProvider services,
        Task started,
        Window window,
        MainWindowViewModel viewModel)
    {
        IInstanceChannel channel = services.GetRequiredService<IInstanceChannel>();
        channel.Requested += (_, e) => Dispatcher.UIThread.Post(
            () => _ = OpenRequestedAsync(started, window, viewModel, e.Paths));
        channel.Listen();
        services.GetRequiredService<IApplicationRestart>().Register();
    }

    /// <summary>
    /// Checks for updates a short while after the window opens, so the check never slows the start, then once a day;
    /// and has a downloaded update installed when Markpad quits, starting it again if the user chose to (PRD UPD-1,
    /// UPD-3, UPD-4).
    /// </summary>
    /// <param name="updates">Finds, downloads and installs updates.</param>
    /// <param name="viewModel">The window's updates.</param>
    /// <param name="desktop">The app's lifetime, which says when Markpad quits.</param>
    private static void KeepUpdated(
        IAppUpdates updates,
        UpdatesViewModel viewModel,
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        DispatcherTimer daily = new DispatcherTimer { Interval = TimeSpan.FromDays(1) };
        daily.Tick += (_, _) => _ = viewModel.CheckQuietlyAsync();
        _ = DispatcherTimer.RunOnce(
            () =>
            {
                _ = viewModel.CheckQuietlyAsync();
                daily.Start();
            },
            TimeSpan.FromSeconds(10));
        desktop.Exit += (_, _) => updates.InstallAtExit(viewModel.RestartsAfterQuit);
    }

    /// <summary>
    /// Builds the window's view model.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="window">The window, which is the page's host and provides the dialogs.</param>
    /// <returns>The view model.</returns>
    private static MainWindowViewModel CreateViewModel(ServiceProvider services, MainWindow window)
    {
        IFileAssociations? associations = OperatingSystem.IsWindows()
            ? services.GetRequiredService<IFileAssociations>()
            : null;
        return new MainWindowViewModel(
            services.GetRequiredService<IWorkspace>(),
            services.GetRequiredService<IRecentFiles>(),
            new DocumentServices
            {
                Renderer = services.GetRequiredService<DocumentRenderer>(),
                Mapper = services.GetRequiredService<DocumentMapper>(),
                Exporter = services.GetRequiredService<DocumentExporter>(),
                Attachments = services.GetRequiredService<IAttachments>(),
                Converter = services.GetRequiredService<IHtmlConverter>(),
                Settings = services.GetRequiredService<ISettingsStore>(),
                Folders = services.GetRequiredService<IFolderReader>(),
                HeadingLinks = services.GetRequiredService<IHeadingLinkWriter>(),
                Notes = services.GetRequiredService<INoteReader>(),
                Syntax = services.GetRequiredService<ISyntaxChecker>(),
            },
            window.Page,
            window,
            new ShellServices
            {
                SettingsFile = Composition.SettingsFile(),
                Logs = Composition.LogFolder(),
                ProblemReport = Composition.ProblemReport(),
                Associations = associations,
                Updates = services.GetRequiredService<IAppUpdates>(),
            });
    }

    /// <summary>
    /// Builds the window and its view model, applies the settings, starts the session, and keeps Markpad updated.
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
        MainWindow window = new MainWindow();
        window.Page.Start(
            services.GetRequiredService<PageResourceServer>(),
            services.GetRequiredService<IEmojiCatalog>(),
            services.GetRequiredService<PageLog>());
        window.Page.ApplySettings(load.Settings);
        MainWindowViewModel viewModel = CreateViewModel(services, window);
        viewModel.NoticeBar.ShowUntilDismissed(Notices.Settings(load));
        window.DataContext = viewModel;
        settings.Changed += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            this.RequestedThemeVariant = VariantFor(settings.Current.Theme);
            window.Page.ApplySettings(settings.Current);
            viewModel.Refresh();
        });
        IAppStateStore state = services.GetRequiredService<IAppStateStore>();
        KeepOutlineLayout(state, window);
        KeepZoom(state, window, viewModel.Zoom);
        Task started = StartAsync(state, window, viewModel, args);
        if (OperatingSystem.IsWindows())
        {
            window.UseWindowsDialogs(
                services.GetRequiredService<IOpenDialog>(),
                services.GetRequiredService<ISaveDialog>());
            JoinWindows(services, started, window, viewModel);
            _ = new SpellingAdviser(window.Page, services.GetRequiredService<ISpelling>());
        }

        KeepUpdated(services.GetRequiredService<IAppUpdates>(), viewModel.Menu.Updates, desktop);
        return window;
    }

    #endregion Private Methods
}
