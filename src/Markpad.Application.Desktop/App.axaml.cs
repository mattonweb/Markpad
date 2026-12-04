namespace Markpad.Application.Desktop;

using System.Linq;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Markpad.Adapter.Markdown;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Application.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Avalonia application and Markpad's composition root: it registers the adapters, builds the window and its
/// view model, and opens the file named on the command line.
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
            MainWindow window = new MainWindow();
            window.Page.Start(services.GetRequiredService<PageResourceServer>());
            MainWindowViewModel viewModel = new MainWindowViewModel(
                services.GetRequiredService<DocumentLoader>(),
                window.Page,
                window);
            window.DataContext = viewModel;
            desktop.MainWindow = window;
            desktop.Exit += (_, _) => services.Dispose();
            OpenFromCommandLine(desktop, viewModel);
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
        services.AddSingleton<DocumentLoader>();
        services.AddSingleton<DocumentAssetReader>();
        services.AddSingleton<RenderResources>();
        services.AddSingleton<PageResourceServer>();
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Opens the file named by the first command-line argument, as Explorer passes it.
    /// </summary>
    /// <param name="desktop">The app's lifetime, which holds the arguments.</param>
    /// <param name="viewModel">The window's view model.</param>
    private static void OpenFromCommandLine(
        IClassicDesktopStyleApplicationLifetime desktop,
        MainWindowViewModel viewModel)
    {
        string? path = desktop.Args?.FirstOrDefault();
        if (path is not null)
        {
            _ = viewModel.OpenPathAsync(path);
        }
    }

    #endregion Private Methods
}
