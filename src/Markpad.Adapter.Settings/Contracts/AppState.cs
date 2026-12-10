namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.Collections.Immutable;

/// <summary>
/// What Markpad remembers between runs that is not a setting the user chose (docs/SDD.md section 7): the recent
/// files, the outline's layout and the zoom level. Window positions may join them later.
/// </summary>
public sealed record AppState
{
    /// <summary>
    /// The state of a first run, or of a state file that cannot be read.
    /// </summary>
    public static readonly AppState Empty = new AppState
    {
        RecentFiles = [],
        Outline = OutlineLayout.Default,
        Zoom = ZoomLevel.Default,
    };

    /// <summary>
    /// Gets the recent files, most recent first.
    /// </summary>
    required public ImmutableArray<RecentFile> RecentFiles { get; init; }

    /// <summary>
    /// Gets the outline's layout.
    /// </summary>
    required public OutlineLayout Outline { get; init; }

    /// <summary>
    /// Gets the document's zoom level.
    /// </summary>
    required public ZoomLevel Zoom { get; init; }

    /// <summary>
    /// Gets this state with other recent files.
    /// </summary>
    /// <param name="files">The recent files, most recent first.</param>
    /// <returns>The new state.</returns>
    public AppState WithRecentFiles(ImmutableArray<RecentFile> files)
    {
        return new AppState { RecentFiles = files, Outline = this.Outline, Zoom = this.Zoom };
    }

    /// <summary>
    /// Gets this state with another outline layout.
    /// </summary>
    /// <param name="outline">The outline's layout.</param>
    /// <returns>The new state.</returns>
    public AppState WithOutline(OutlineLayout outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        return new AppState { RecentFiles = this.RecentFiles, Outline = outline, Zoom = this.Zoom };
    }

    /// <summary>
    /// Gets this state with another zoom level.
    /// </summary>
    /// <param name="zoom">The zoom level.</param>
    /// <returns>The new state.</returns>
    public AppState WithZoom(ZoomLevel zoom)
    {
        return new AppState { RecentFiles = this.RecentFiles, Outline = this.Outline, Zoom = zoom };
    }
}
