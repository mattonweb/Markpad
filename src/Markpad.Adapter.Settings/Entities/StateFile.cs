namespace Markpad.Adapter.Settings.Entities;

using System.Collections.Immutable;

/// <summary>
/// The JSON shape of <c>state.json</c>.
/// </summary>
internal sealed record StateFile
{
    /// <summary>
    /// The format this version of Markpad writes.
    /// </summary>
    public const int CurrentFormat = 1;

    /// <summary>
    /// Gets the file's format.
    /// </summary>
    required public int Format { get; init; }

    /// <summary>
    /// Gets the recent files' paths, most recent first. A file written by hand may leave it out.
    /// </summary>
    public ImmutableArray<string?> RecentFiles { get; init; }

    /// <summary>
    /// Gets the outline's layout. A file written before milestone 8 has none.
    /// </summary>
    public OutlineEntry? Outline { get; init; }

    /// <summary>
    /// Gets the zoom level, as a percentage. A file written before the zoom existed has none.
    /// </summary>
    public int? Zoom { get; init; }
}
