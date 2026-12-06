namespace Markpad.Application.Desktop;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using Avalonia;
using Markpad.Adapter.Shell.Contracts;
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
    /// with a hook's arguments, it carries out the hook and ends there.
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

        return AppBuilder
            .Configure(() => new App { Services = services })
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Configures Avalonia with no services, for the XAML previewer, which calls this method by name.
    /// </summary>
    /// <returns>The configured builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<App>();
        return builder.UsePlatformDetect();
    }

    #endregion Public Methods

    #region Private Methods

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
