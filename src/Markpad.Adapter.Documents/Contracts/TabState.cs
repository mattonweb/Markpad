namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// What the session store keeps about one tab in <c>session.json</c> (docs/SDD.md section 5.6).
/// </summary>
public sealed record TabState
{
    /// <summary>
    /// Gets the tab's identifier.
    /// </summary>
    required public TabId Id { get; init; }

    /// <summary>
    /// Gets the file the tab shows, or <see langword="null"/> for an untitled tab.
    /// </summary>
    public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets how the tab shows its document.
    /// </summary>
    required public TabMode Mode { get; init; }

    /// <summary>
    /// Gets the cursor's position in the session text.
    /// </summary>
    required public TextPosition Cursor { get; init; }

    /// <summary>
    /// Gets the position of the first line in view, which survives a change of window size where a pixel offset
    /// would not.
    /// </summary>
    required public TextPosition ScrollTop { get; init; }

    /// <summary>
    /// Gets the hash of the file as last loaded or saved, or <see langword="null"/> for an untitled tab. A restored
    /// tab compares it with the file on disk (PRD SESS-5).
    /// </summary>
    public ContentHash? Hash { get; init; }

    /// <summary>
    /// Gets the encoding the user reopened the file in, or <see langword="null"/> when Markpad detects it.
    /// </summary>
    public CodePage? ReadAs { get; init; }

    /// <summary>
    /// Gets the ending the tab's next new line takes, which a file with no line breaks does not say, or
    /// <see langword="null"/> when the store does not either.
    /// </summary>
    public LineEnding? NextEnding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the tab has text the file does not, held in its own file in the store.
    /// </summary>
    required public bool Unsaved { get; init; }
}
