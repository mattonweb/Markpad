namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How a tab's file on disk relates to the tab's text, after the external-change table in docs/SDD.md section 5.5.
/// </summary>
public enum DiskState
{
    /// <summary>
    /// The file is as last loaded or saved, or the tab has no file.
    /// </summary>
    Current,

    /// <summary>
    /// Another program changed the file while the tab had unsaved changes: the bar offers Reload or Keep Mine.
    /// </summary>
    ChangedOnDisk,

    /// <summary>
    /// The file has grown past 10 MB: the tab keeps its text and the bar says it cannot be reloaded.
    /// </summary>
    TooLargeToReload,

    /// <summary>
    /// The file was deleted or renamed: the tab keeps its text and Save becomes Save As.
    /// </summary>
    Missing,
}
