namespace Markpad.Adapter.Documents.Contracts;

using System.Collections.Immutable;

/// <summary>
/// What a folder holds directly: its folders and its files, each in no particular order.
/// </summary>
public sealed record FolderListing
{
    /// <summary>
    /// Gets the folders in the folder.
    /// </summary>
    required public ImmutableArray<FolderPath> Folders { get; init; }

    /// <summary>
    /// Gets the files in the folder.
    /// </summary>
    required public ImmutableArray<DocumentPath> Files { get; init; }
}
