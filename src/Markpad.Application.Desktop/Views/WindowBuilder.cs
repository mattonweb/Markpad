namespace Markpad.Application.Desktop.Views;

using System;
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
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds a window and its view model from the services <see cref="Composition"/> registered: its page, the settings
/// as they are and as they change, its outline and zoom kept for the next start, and on Windows its dialogs and spell
/// checking. Each window gets its own page; every window shares the services.
/// </summary>
internal static class WindowBuilder
{
    #region Public Methods

    /// <summary>
    /// Builds a window, not yet shown.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="workspace">The window's view of the workspace.</param>
    /// <returns>The window, whose data context is its view model.</returns>
    public static MainWindow Create(ServiceProvider services, IWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(workspace);
        ISettingsStore settings = services.GetRequiredService<ISettingsStore>();
        MainWindow window = new MainWindow();
        window.Page.Start(
            services.GetRequiredService<PageResourceServer>(),
            services.GetRequiredService<IEmojiCatalog>(),
            services.GetRequiredService<PageLog>());
        window.Page.ApplySettings(settings.Current);
        MainWindowViewModel viewModel = CreateViewModel(services, workspace, window);
        window.DataContext = viewModel;
        DroppedFiles dropped = new DroppedFiles(
            window.Page,
            viewModel.Commands.OpenDocumentAsync,
            services.GetRequiredService<IFolderReader>(),
            viewModel.NoticeBar);
        FileDrops.Attach(window, dropped.OpenAsync);
        KeepApplyingSettings(settings, window, viewModel);
        IAppStateStore state = services.GetRequiredService<IAppStateStore>();
        KeepOutlineLayout(state, window);
        KeepZoom(state, window, viewModel.Zoom);
        if (OperatingSystem.IsWindows())
        {
            window.UseWindowsDialogs(
                services.GetRequiredService<IOpenDialog>(),
                services.GetRequiredService<ISaveDialog>());
            _ = new SpellingAdviser(window.Page, services.GetRequiredService<ISpelling>());
        }

        return window;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Applies the settings to the window's page each time they change, until the window closes.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="window">The window.</param>
    /// <param name="viewModel">The window's view model, which shows its tab again.</param>
    private static void KeepApplyingSettings(ISettingsStore settings, MainWindow window, MainWindowViewModel viewModel)
    {
        void OnChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
        {
            window.Page.ApplySettings(settings.Current);
            viewModel.Refresh();
        });

        settings.Changed += OnChanged;
        window.Closed += (_, _) => settings.Changed -= OnChanged;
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
    /// Builds the window's view model.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="workspace">The window's view of the workspace.</param>
    /// <param name="window">The window, which is the page's host and provides the dialogs.</param>
    /// <returns>The view model.</returns>
    private static MainWindowViewModel CreateViewModel(
        ServiceProvider services,
        IWorkspace workspace,
        MainWindow window)
    {
        IFileAssociations? associations = OperatingSystem.IsWindows()
            ? services.GetRequiredService<IFileAssociations>()
            : null;
        return new MainWindowViewModel(
            workspace,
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

    #endregion Private Methods
}
