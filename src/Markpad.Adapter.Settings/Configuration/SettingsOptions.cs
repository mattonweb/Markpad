namespace Markpad.Adapter.Settings.Configuration;

using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Where the settings adapter keeps its files.
/// </summary>
public sealed record SettingsOptions
{
    /// <summary>
    /// Gets the folder the app state is kept in: <c>%LOCALAPPDATA%\Markpad</c> in the application, which Windows does
    /// not roam or sync.
    /// </summary>
    required public StateFolder StateFolder { get; init; }
}
