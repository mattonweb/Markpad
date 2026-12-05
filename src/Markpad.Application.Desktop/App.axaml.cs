namespace Markpad.Application.Desktop;

using System;
using System.Globalization;
using System.IO;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Settings;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Application.Desktop.Views;
using Markpad.Orchestrator.Export;
using Markpad.Orchestrator.Workspace;
using Markpad.Orchestrator.Workspace.Configuration;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Avalonia application and Markpad's composition root: it registers the adapters, builds the window and its
/// view model, and starts the session: the tabs kept at the last quit, then the files named on the command line.
/// </summary>
internal sealed partial class App : Avalonia.Application
{
    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ServiceProvider services = BuildServices();
            _ = services.GetRequiredService<DocumentMapper>().WarmUpAsync();
            MainWindow window = new MainWindow();
            window.Page.Start(services.GetRequiredService<PageResourceServer>());
            MainWindowViewModel viewModel = new MainWindowViewModel(
                services.GetRequiredService<IWorkspace>(),
                services.GetRequiredService<IRecentFiles>(),
                new DocumentServices
                {
                    Renderer = services.GetRequiredService<DocumentRenderer>(),
                    Mapper = services.GetRequiredService<DocumentMapper>(),
                    Exporter = services.GetRequiredService<DocumentExporter>(),
                    Attachments = services.GetRequiredService<IAttachments>(),
                },
                window.Page,
                window);
            window.DataContext = viewModel;
            desktop.MainWindow = window;
            desktop.Exit += (_, _) => services.Dispose();
            _ = viewModel.StartAsync(desktop.Args ?? []);
        }

        base.OnFrameworkInitializationCompleted();
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Registers every service the window uses.
    /// </summary>
    /// <returns>The service provider. The caller disposes it when the app exits.</returns>
    private static ServiceProvider BuildServices()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddMarkdownAdapter();
        services.AddDocumentsAdapter(CreateDocumentsOptions());
        services.AddSettingsAdapter(new SettingsOptions { StateFolder = new StateFolder(LocalMarkpadFolder()) });
        services.AddWorkspaceOrchestrator(new WorkspaceOptions { RestoreSession = true });
        services.AddExportOrchestrator();
        services.AddSingleton<DocumentRenderer>();
        services.AddSingleton<DocumentMapper>();
        services.AddSingleton<DocumentExporter>();
        services.AddSingleton<DocumentAssetReader>();
        services.AddSingleton<RenderResources>();
        services.AddSingleton<PageResourceServer>();
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Builds the documents adapter's options: the system's ANSI code page for files that are neither UTF-8 nor
    /// marked (PRD OPEN-8), and the session store in the local, unsynced application-data folder (PRD SESS-7).
    /// </summary>
    /// <returns>The options.</returns>
    private static DocumentsOptions CreateDocumentsOptions()
    {
        return new DocumentsOptions
        {
            FallbackCodePage = new CodePage(CultureInfo.CurrentCulture.TextInfo.ANSICodePage),
            SessionFolder = new FolderPath(Path.Combine(LocalMarkpadFolder(), "Session")),
        };
    }

    /// <summary>
    /// Gets Markpad's folder in the local, unsynced application-data folder, which holds the session store and the
    /// app state (PRD SESS-7, docs/SDD.md section 7).
    /// </summary>
    /// <returns>The folder's path.</returns>
    private static string LocalMarkpadFolder()
    {
        string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localData, "Markpad");
    }

    #endregion Private Methods
}
