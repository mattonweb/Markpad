namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// What happened to a watched file on disk (docs/SDD.md section 5.5).
/// </summary>
public enum DiskChangeKind
{
    /// <summary>
    /// The file's content may have changed; the change carries the file as read now.
    /// </summary>
    Changed,

    /// <summary>
    /// The file was deleted or renamed away.
    /// </summary>
    Deleted,

    /// <summary>
    /// The file has grown past the 10 MB limit and was not read (PRD OPEN-10).
    /// </summary>
    TooLarge,
}
