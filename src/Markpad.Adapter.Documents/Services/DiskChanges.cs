namespace Markpad.Adapter.Documents.Services;

using System;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Turns the read that follows a file-system event into the change the watcher reports.
/// </summary>
internal static class DiskChanges
{
    #region Public Methods

    /// <summary>
    /// Describes a watched file as read after an event.
    /// </summary>
    /// <param name="path">The watched file's real path.</param>
    /// <param name="outcome">The read.</param>
    /// <returns>The change, or <see langword="null"/> when the file could not be read, so nothing is
    /// reported.</returns>
    public static DiskChange? From(DocumentPath path, ReadOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        return outcome.Status switch
        {
            ReadStatus.Loaded =>
                new DiskChange { Kind = DiskChangeKind.Changed, Path = path, Document = outcome.Document },
            ReadStatus.NotFound =>
                new DiskChange { Kind = DiskChangeKind.Deleted, Path = path },
            ReadStatus.TooLarge =>
                new DiskChange { Kind = DiskChangeKind.TooLarge, Path = path },
            _ =>
                null,
        };
    }

    #endregion
}
