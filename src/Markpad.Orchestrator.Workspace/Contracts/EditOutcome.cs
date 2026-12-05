namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The result of applying an editor's change set.
/// </summary>
public sealed record EditOutcome
{
    /// <summary>
    /// Gets how applying went.
    /// </summary>
    required public EditStatus Status { get; init; }

    /// <summary>
    /// Gets the tab after the changes, or as it is when the page must resynchronize.
    /// </summary>
    public TabSnapshot? Tab { get; init; }
}
