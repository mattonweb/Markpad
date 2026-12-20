namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// A tab on its way from one window to another (PRD TAB-4): what the other window shows, the Untitled number it keeps,
/// and its undo history.
/// </summary>
internal sealed record MovedTab
{
    /// <summary>
    /// Gets the workspace's snapshot of the tab.
    /// </summary>
    required public TabSnapshot Snapshot { get; init; }

    /// <summary>
    /// Gets the number the tab shows while it is untitled, so Untitled 2 is still Untitled 2 in the other window.
    /// </summary>
    required public int UntitledNumber { get; init; }

    /// <summary>
    /// Gets the tab's undo history, or <see langword="null"/> when the page gave none.
    /// </summary>
    public EditHistory? History { get; init; }
}
