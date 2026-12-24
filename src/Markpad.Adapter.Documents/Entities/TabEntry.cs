namespace Markpad.Adapter.Documents.Entities;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One tab in <c>session.json</c>, as it is written.
/// </summary>
internal sealed record TabEntry
{
    /// <summary>
    /// Gets the tab's identifier, as 32 hexadecimal digits.
    /// </summary>
    required public string Id { get; init; }

    /// <summary>
    /// Gets the file's path, or <see langword="null"/> for an untitled tab.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    /// Gets the tab's mode.
    /// </summary>
    required public TabMode Mode { get; init; }

    /// <summary>
    /// Gets the cursor's position.
    /// </summary>
    required public int Cursor { get; init; }

    /// <summary>
    /// Gets the position of the first line in view.
    /// </summary>
    required public int ScrollTop { get; init; }

    /// <summary>
    /// Gets the hash of the file as last loaded or saved, or <see langword="null"/>.
    /// </summary>
    public string? Hash { get; init; }

    /// <summary>
    /// Gets the code page the user reopened the file in, or <see langword="null"/> when Markpad detects it.
    /// </summary>
    public int? ReadAs { get; init; }

    /// <summary>
    /// Gets the ending the tab's next new line takes, or <see langword="null"/> in a file written before Markpad kept
    /// it.
    /// </summary>
    public LineEnding? NextEnding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the tab has unsaved text in the store.
    /// </summary>
    required public bool Unsaved { get; init; }
}
