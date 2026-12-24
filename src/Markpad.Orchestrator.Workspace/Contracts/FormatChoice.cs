namespace Markpad.Orchestrator.Workspace.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The encoding and line endings a tab's next save writes, as chosen in the status bar (PRD EDIT-10) or in the
/// settings for a new file (PRD EDIT-17).
/// </summary>
public sealed record FormatChoice
{
    /// <summary>
    /// Gets the encoding.
    /// </summary>
    required public CodePage Encoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file starts with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Gets the ending every line break takes, or <see langword="null"/> to keep each line's own.
    /// </summary>
    public LineEnding? LineEnding { get; init; }
}
