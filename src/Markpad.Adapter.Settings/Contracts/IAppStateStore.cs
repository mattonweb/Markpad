namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Keeps the app's state in <c>state.json</c>, in the folder <see cref="Configuration.SettingsOptions.StateFolder"/>
/// names (docs/SDD.md section 7). The user's settings file is separate, so it never changes on its own.
/// </summary>
public interface IAppStateStore
{
    /// <summary>
    /// Reads the state. Entries that are not fully qualified paths are skipped, and an outline layout that cannot be
    /// used reads as <see cref="OutlineLayout.Default"/>.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The state, or <see cref="AppState.Empty"/> when there is none or it cannot be read.</returns>
    Task<AppState> ReadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes part of the state: reads the file, applies the change, and writes it back, one update at a time, so
    /// the recent files and the outline never write over each other. The file is written beside the old one and then
    /// moved over it, so a crash mid-write leaves the previous state.
    /// </summary>
    /// <param name="change">Gives the new state from the state on disk.</param>
    /// <param name="cancellationToken">A token that cancels the update before the file is replaced.</param>
    /// <returns><see langword="true"/> when the state is on disk; <see langword="false"/> when it could not be
    /// written and the previous state remains.</returns>
    Task<bool> UpdateAsync(Func<AppState, AppState> change, CancellationToken cancellationToken = default);
}
