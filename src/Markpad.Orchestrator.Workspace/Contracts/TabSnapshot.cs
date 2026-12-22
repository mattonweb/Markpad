namespace Markpad.Orchestrator.Workspace.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A tab as it is now: what the window needs to show it.
/// </summary>
public sealed record TabSnapshot
{
    /// <summary>
    /// Gets the tab's identifier.
    /// </summary>
    required public TabId Id { get; init; }

    /// <summary>
    /// Gets the file's real path, or <see langword="null"/> for an untitled tab.
    /// </summary>
    public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets the session text, or <see langword="null"/> for a restored tab that has not been selected yet
    /// (PRD SESS-6).
    /// </summary>
    public SessionText? Text { get; init; }

    /// <summary>
    /// Gets the version of <see cref="Text"/>.
    /// </summary>
    required public TextVersion Version { get; init; }

    /// <summary>
    /// Gets the format the text is saved in, or <see langword="null"/> when the tab is not loaded yet.
    /// </summary>
    public TextFormat? Format { get; init; }

    /// <summary>
    /// Gets the encoding the file was last read or saved in, which <see cref="Format"/> differs from once another is
    /// chosen for the next save, or <see langword="null"/> when the tab has no file or is not loaded yet.
    /// </summary>
    public CodePage? FileEncoding { get; init; }

    /// <summary>
    /// Gets how the tab shows its document.
    /// </summary>
    required public TabMode Mode { get; init; }

    /// <summary>
    /// Gets the cursor's position.
    /// </summary>
    required public TextPosition Cursor { get; init; }

    /// <summary>
    /// Gets the position of the first line in view.
    /// </summary>
    required public TextPosition ScrollTop { get; init; }

    /// <summary>
    /// Gets a value indicating whether the text differs from the file as last loaded or saved (PRD SAVE-3).
    /// </summary>
    required public bool Modified { get; init; }

    /// <summary>
    /// Gets a value indicating whether the text or its line endings differ from the file's, whatever its encoding:
    /// what reopening the file would lose (PRD EDIT-16).
    /// </summary>
    public bool TextModified { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file could not be decoded without loss, so it opens read-only
    /// (PRD OPEN-8).
    /// </summary>
    required public bool ReadOnly { get; init; }

    /// <summary>
    /// Gets how the file on disk relates to the text.
    /// </summary>
    required public DiskState Disk { get; init; }
}
