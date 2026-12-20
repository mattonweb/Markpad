namespace Markpad.Application.Desktop.Bridge;

using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// A tab's undo history as the page wrote it, for a tab moving to another window (PRD TAB-4). The host never reads
/// it: it hands it to the other window's page with the tab's text, and only while the text is at the same version.
/// </summary>
internal sealed record EditHistory
{
    /// <summary>
    /// Gets the version of the tab's text the history belongs to.
    /// </summary>
    required public TextVersion Version { get; init; }

    /// <summary>
    /// Gets the history, as the JSON object the page wrote.
    /// </summary>
    required public string Json { get; init; }
}
