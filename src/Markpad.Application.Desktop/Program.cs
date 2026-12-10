namespace Markpad.Application.Desktop;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using Avalonia;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Application.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Starts Markpad, or hands the command line to the Markpad already running (PRD OPEN-4, OPEN-6).
/// </summary>
internal static class Program
{
    #region Public Methods

    /// <summary>
    /// Starts Avalonia with the classic desktop lifetime, unless another Markpad is running, which then opens the
    /// files named on the command line and comes to the front. Each argument is a file to open. Run by the installer
    /// with a hook's arguments, it carries out the hook and ends there. The log records the start and the quit.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        Installation.Hooks().Run();
        using ServiceProvider services = Composition.BuildServices();
        if (OperatingSystem.IsWindows() && HandOff(services, args))
        {
            return 0;
        }

        RunLog log = services.GetRequiredService<RunLog>();
        log.Start();
        int exitCode = AppBuilder
            .Configure(() => new App { Services = services })
            .UsePlatformDetect()
            .With(LinuxOptions())
            .StartWithClassicDesktopLifetime(args);
        log.Quit(exitCode);
        return exitCode;
    }

    /// <summary>
    /// Configures Avalonia with no services, for the XAML previewer, which calls this method by name.
    /// </summary>
    /// <returns>The configured builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<App>();
        return builder.UsePlatformDetect().With(LinuxOptions());
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds the options for X11, which Windows ignores. The window draws its own title bar, which on Windows takes
    /// the place of the system's; an X11 window manager would still draw its own above it, so Avalonia draws the
    /// window's frame itself, with its resize borders, and the window manager draws none. Avalonia marks the option
    /// experimental; its version is pinned, so it changes only when the pin does.
    /// </summary>
    /// <returns>The options.</returns>
    private static X11PlatformOptions LinuxOptions()
    {
#pragma warning disable AVALONIA_X11_CSD // Experimental: without it a window manager draws a second title bar.
        return new X11PlatformOptions { EnableDrawnDecorations = true };
#pragma warning restore AVALONIA_X11_CSD
    }

    /// <summary>
    /// Becomes the running instance, or sends the command line's files, as full paths, to the one already running.
    /// When that instance does not answer, this one starts after all rather than open nothing.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <returns><see langword="true"/> when the running instance took the files, so this one exits.</returns>
    [SupportedOSPlatform("windows")]
    private static bool HandOff(ServiceProvider services, string[] args)
    {
        IInstanceChannel channel = services.GetRequiredService<IInstanceChannel>();
        if (channel.TryClaim())
        {
            return false;
        }

        ImmutableArray<RequestedPath> paths = [.. args.Where(arg => arg.Length > 0).Select(FullPath)];
        return channel.Send(paths);
    }

    /// <summary>
    /// Gets an argument as a full path, since the running instance has its own current folder.
    /// </summary>
    /// <param name="arg">The argument.</param>
    /// <returns>The path; the argument as given when it is not a path.</returns>
    [SupportedOSPlatform("windows")]
    private static RequestedPath FullPath(string arg)
    {
        try
        {
            return new RequestedPath(Path.GetFullPath(arg));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException
            or PathTooLongException)
        {
            return new RequestedPath(arg);
        }
    }

    #endregion Private Methods
}
