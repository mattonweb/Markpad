namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// One batch of the editor's changes to a tab, made against a version of its text (docs/SDD.md section 5.3).
/// </summary>
internal sealed record EditsSent : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the version the changes were made against.
    /// </summary>
    required public TextVersion BaseVersion { get; init; }

    /// <summary>
    /// Gets the changes, each against the text at <see cref="BaseVersion"/>.
    /// </summary>
    required public ChangeSet Changes { get; init; }
}
