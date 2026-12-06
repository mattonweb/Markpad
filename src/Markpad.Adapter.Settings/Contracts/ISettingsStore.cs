namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Keeps the user's settings in <c>settings.json</c>, in the folder
/// <see cref="Configuration.SettingsOptions.SettingsFolder"/> names, and holds the settings in effect (docs/SDD.md
/// section 7). Each key is checked on its own: a value Markpad cannot use falls back to its default and is reported,
/// and a file that is not JSON is never written over (PRD UI-3).
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Raised after <see cref="SaveAsync"/> puts new settings in effect, on whichever thread saved them.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets the settings in effect: the defaults until <see cref="Load"/> runs.
    /// </summary>
    AppSettings Current { get; }

    /// <summary>
    /// Reads the settings file and puts its settings in effect. It is synchronous because the window needs its theme
    /// before its first frame; the file is small.
    /// </summary>
    /// <returns>The settings, and the keys that were ignored.</returns>
    SettingsLoad Load();

    /// <summary>
    /// Writes settings to the file and puts them in effect. Keys Markpad does not know are kept; a setting with its
    /// default value is left out of the file. The file is written beside the old one and then moved over it.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns>How the write went.</returns>
    Task<SettingsSaveStatus> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
