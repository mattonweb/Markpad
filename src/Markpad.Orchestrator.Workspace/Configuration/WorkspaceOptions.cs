namespace Markpad.Orchestrator.Workspace.Configuration;

/// <summary>
/// Options for the workspace.
/// </summary>
public sealed record WorkspaceOptions
{
    /// <summary>
    /// Gets a value indicating whether tabs and unsaved text are kept across restarts. When false, the session store
    /// is neither written nor read (PRD SESS-8).
    /// </summary>
    required public bool RestoreSession { get; init; }
}
