namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How applying an editor's change set went (docs/SDD.md section 5.3).
/// </summary>
public enum EditStatus
{
    /// <summary>
    /// The changes were applied.
    /// </summary>
    Applied,

    /// <summary>
    /// The changes were made against another version, or do not fit the text: the page must take the tab's text
    /// again.
    /// </summary>
    Resync,

    /// <summary>
    /// No such tab, or the tab is not loaded.
    /// </summary>
    UnknownTab,
}
