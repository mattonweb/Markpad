namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A change to a watched file, reported after the file has been quiet for the watcher's debounce. A reported change
/// may leave the content as it was, such as a sync tool touching the timestamp: the caller compares
/// <see cref="LoadedDocument.Hash"/> with the hashes it last loaded and saved (docs/SDD.md section 5.5).
/// </summary>
public sealed record DiskChange
{
    /// <summary>
    /// Gets what happened.
    /// </summary>
    required public DiskChangeKind Kind { get; init; }

    /// <summary>
    /// Gets the watched file's real path.
    /// </summary>
    required public DocumentPath Path { get; init; }

    /// <summary>
    /// Gets the file as read after the change, when <see cref="Kind"/> is <see cref="DiskChangeKind.Changed"/>.
    /// </summary>
    public LoadedDocument? Document { get; init; }
}
