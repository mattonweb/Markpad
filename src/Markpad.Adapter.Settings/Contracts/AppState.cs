namespace Markpad.Adapter.Settings.Contracts;

using System.Collections.Immutable;

/// <summary>
/// What Markpad remembers between runs that is not a setting the user chose (docs/SDD.md section 7). For now that is
/// the recent files; window positions and zoom join it later.
/// </summary>
public sealed record AppState
{
    /// <summary>
    /// The state of a first run, or of a state file that cannot be read.
    /// </summary>
    public static readonly AppState Empty = new AppState { RecentFiles = [] };

    /// <summary>
    /// Gets the recent files, most recent first.
    /// </summary>
    required public ImmutableArray<RecentFile> RecentFiles { get; init; }
}
