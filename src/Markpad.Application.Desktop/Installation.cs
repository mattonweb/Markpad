namespace Markpad.Application.Desktop;

using System;
using System.Runtime.Versioning;
using Markpad.Adapter.Shell.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Velopack;

/// <summary>
/// The installer's hooks (PRD QUAL-5, docs/SDD.md section 6). Velopack installs Markpad for the current user and runs
/// the installed program with a hook's arguments after it installs or updates it and before it uninstalls it, on
/// Windows only. Each hook here registers Markpad with Windows or removes the registration, and Velopack then ends the
/// process. Started any other way, the program goes on as usual. Updates stay off in phase 1 (PRD principle 4):
/// Markpad never checks for one, and none is applied at startup.
/// </summary>
internal static class Installation
{
    #region Public Methods

    /// <summary>
    /// Sets up the hooks. <c>Main</c> runs them first of all, before any other code, as Velopack asks.
    /// </summary>
    /// <returns>Velopack's startup, ready to run.</returns>
    public static VelopackApp Hooks()
    {
        VelopackApp app = VelopackApp.Build().SetAutoApplyOnStartup(false);
        return OperatingSystem.IsWindows() ? WithWindowsHooks(app) : app;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Adds the hooks, which Velopack runs on Windows only.
    /// </summary>
    /// <param name="app">Velopack's startup.</param>
    /// <returns>The same startup, with the hooks.</returns>
    [SupportedOSPlatform("windows")]
    private static VelopackApp WithWindowsHooks(VelopackApp app)
    {
        return app
            .OnAfterInstallFastCallback(_ => Register())
            .OnAfterUpdateFastCallback(_ => Register())
            .OnBeforeUninstallFastCallback(_ => Unregister());
    }

    /// <summary>
    /// Registers Markpad at the installed program's path, in "Open with" and Default apps. A registration Windows
    /// refuses leaves Markpad installed; the window menu's Make Markpad the default app registers it again.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static void Register()
    {
        using ServiceProvider services = Composition.BuildServices();
        _ = services.GetRequiredService<IFileAssociations>().Register();
    }

    /// <summary>
    /// Removes the registration before the program's files go, so Explorer offers no Markpad that is not there.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static void Unregister()
    {
        using ServiceProvider services = Composition.BuildServices();
        _ = services.GetRequiredService<IFileAssociations>().Unregister();
    }

    #endregion Private Methods
}
