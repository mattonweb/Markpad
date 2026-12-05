namespace Markpad.Orchestrator.Workspace.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The result of opening a file.
/// </summary>
public sealed record OpenOutcome
{
    /// <summary>
    /// Gets how opening went.
    /// </summary>
    required public OpenStatus Status { get; init; }

    /// <summary>
    /// Gets the tab, when the file opened or was already open.
    /// </summary>
    public TabSnapshot? Tab { get; init; }

    /// <summary>
    /// Gets the file's size, when it was refused for its size or content.
    /// </summary>
    public FileSize? Size { get; init; }
}
