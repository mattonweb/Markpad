namespace Markpad.Adapter.Settings.Configuration;

using System;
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

    /// <summary>
    /// Gets the folder the user's settings file is kept in: <c>%APPDATA%\Markpad</c> in the application.
    /// </summary>
    required public StateFolder SettingsFolder { get; init; }

    /// <summary>
    /// Gets the address of the settings file's JSON schema, which a settings file Markpad writes names in its
    /// <c>$schema</c> key so an editor can check and complete it; <see langword="null"/> to name none.
    /// </summary>
    public Uri? SchemaAddress { get; init; }
}
