namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The result of saving a tab.
/// </summary>
public sealed record TabSaveOutcome
{
    /// <summary>
    /// Gets how saving went.
    /// </summary>
    required public TabSaveStatus Status { get; init; }

    /// <summary>
    /// Gets the tab after the save.
    /// </summary>
    public TabSnapshot? Tab { get; init; }
}
