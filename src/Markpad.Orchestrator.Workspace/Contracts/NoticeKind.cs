namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// What the workspace decided about a change to a tab's file on disk (docs/SDD.md section 5.5).
/// </summary>
public enum NoticeKind
{
    /// <summary>
    /// The tab had no unsaved changes and took the file's new text: the page receives it, keeping the cursor and
    /// scroll position.
    /// </summary>
    Reloaded,

    /// <summary>
    /// The tab's disk state changed: show or clear its bar, as <see cref="TabSnapshot.Disk"/> says.
    /// </summary>
    DiskStateChanged,
}
