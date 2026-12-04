namespace Markpad.Application.Desktop;

using System;
using Avalonia;

/// <summary>
/// Starts Markpad.
/// </summary>
internal static class Program
{
    #region Public Methods

    /// <summary>
    /// Starts Avalonia with the classic desktop lifetime. The first argument, when there is one, is a file to open.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Configures Avalonia. The XAML previewer calls this method by name.
    /// </summary>
    /// <returns>The configured builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<App>();
        return builder.UsePlatformDetect();
    }

    #endregion Public Methods
}
