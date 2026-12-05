namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The result of saving a file.
/// </summary>
public sealed record SaveOutcome
{
    /// <summary>
    /// Gets how saving ended.
    /// </summary>
    required public SaveStatus Status { get; init; }

    /// <summary>
    /// Gets the hash of the bytes written when <see cref="Status"/> is <see cref="SaveStatus.Saved"/>, so the watcher
    /// can tell Markpad's own save from a change by another program (PRD SAVE-6).
    /// </summary>
    public ContentHash? Hash { get; init; }

    /// <summary>
    /// Gets the real location written when the file was saved.
    /// </summary>
    public DocumentPath? RealPath { get; init; }
}
