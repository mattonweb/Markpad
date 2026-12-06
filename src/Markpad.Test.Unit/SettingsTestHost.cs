namespace Markpad.Test.Unit;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Settings;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds the settings adapter over a fake file system, with an invented user's state folder.
/// </summary>
internal static class SettingsTestHost
{
    #region Public Fields

    /// <summary>
    /// The state file the test host's options lead to.
    /// </summary>
    public const string StatePath = @"C:\Users\gardener\AppData\Local\Markpad\state.json";

    /// <summary>
    /// The settings file the test host's options lead to.
    /// </summary>
    public const string SettingsPath = @"C:\Users\gardener\AppData\Roaming\Markpad\settings.json";

    /// <summary>
    /// The adapter's options, naming the invented user's state and settings folders, with no schema address.
    /// </summary>
    public static readonly SettingsOptions Options = new SettingsOptions
    {
        StateFolder = new StateFolder(@"C:\Users\gardener\AppData\Local\Markpad"),
        SettingsFolder = new StateFolder(@"C:\Users\gardener\AppData\Roaming\Markpad"),
    };

    #endregion Public Fields

    #region Public Methods

    /// <summary>
    /// Registers the adapter over a file system.
    /// </summary>
    /// <param name="fileSystem">The file system, usually a fake one.</param>
    /// <returns>The services. The caller disposes them.</returns>
    public static ServiceProvider CreateProvider(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(fileSystem);
        services.AddSettingsAdapter(Options);
        return services.BuildServiceProvider();
    }

    #endregion Public Methods
}
