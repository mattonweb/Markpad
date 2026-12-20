namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The page has sent every change it held for a tab: the answer to a flush before a save, or before the tab moves to
/// another window, when it carries the tab's undo history.
/// </summary>
internal sealed record Flushed : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the tab's version in the page, or <see langword="null"/> when the page does not hold the tab.
    /// </summary>
    public TextVersion? Version { get; init; }

    /// <summary>
    /// Gets the tab's undo history, or <see langword="null"/> when the host did not ask for it.
    /// </summary>
    public EditHistory? History { get; init; }
}
