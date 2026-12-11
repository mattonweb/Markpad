namespace Markpad.Orchestrator.Workspace.Contracts;

using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Reads the note a link points to, for the preview that shows while the pointer rests on the link (docs/SDD.md
/// section 12.23).
/// </summary>
public interface INoteReader
{
    /// <summary>
    /// Reads a note's text: an open tab's, unsaved changes and all, when a tab holds the note, and otherwise the
    /// file's.
    /// </summary>
    /// <param name="path">The note's path.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>
    /// The text, or <see langword="null"/> when the note cannot be read as text or is longer than a preview shows,
    /// 1,048,576 characters, the size a note embed stops at.
    /// </returns>
    Task<SessionText?> ReadAsync(DocumentPath path, CancellationToken cancellationToken = default);
}
