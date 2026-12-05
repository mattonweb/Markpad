namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How saving a tab went (PRD SAVE-1 to SAVE-8).
/// </summary>
public enum TabSaveStatus
{
    /// <summary>
    /// The text is on disk.
    /// </summary>
    Saved,

    /// <summary>
    /// The tab has no file, its file is missing, or it opened read-only: the window asks where to save it.
    /// </summary>
    NeedsPath,

    /// <summary>
    /// The text holds characters the file's encoding cannot represent; nothing was written.
    /// </summary>
    Unencodable,

    /// <summary>
    /// Windows refused the write; the file is as it was.
    /// </summary>
    Refused,

    /// <summary>
    /// No such tab, or the tab is not loaded.
    /// </summary>
    UnknownTab,
}
