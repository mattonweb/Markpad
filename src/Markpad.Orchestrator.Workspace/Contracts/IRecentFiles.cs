namespace Markpad.Orchestrator.Workspace.Contracts;

using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The last files opened or saved, most recent first (PRD OPEN-5). The workspace records each file it opens or saves,
/// and forgets one that no longer exists when it is opened from the list.
/// </summary>
public interface IRecentFiles
{
    /// <summary>
    /// Raised when the list changes, on whichever thread changed it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets the files, most recent first.
    /// </summary>
    ImmutableArray<DocumentPath> Files { get; }

    /// <summary>
    /// Reads the list kept at the last run. Files recorded before it completes stay at the front.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>A task that completes when the list is read.</returns>
    Task LoadAsync(CancellationToken cancellationToken = default);
}
