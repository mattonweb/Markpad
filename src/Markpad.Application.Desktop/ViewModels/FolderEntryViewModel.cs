namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One row of the folder list: a folder, which a click lists, or a file, which a click opens in a tab.
/// </summary>
internal sealed record FolderEntryViewModel
{
    /// <summary>
    /// Gets the name the row shows.
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets the folder, when the row is one; otherwise <see langword="null"/>.
    /// </summary>
    public FolderPath? Folder { get; init; }

    /// <summary>
    /// Gets the file, when the row is one; otherwise <see langword="null"/>.
    /// </summary>
    public DocumentPath? File { get; init; }

    /// <summary>
    /// Gets a value indicating whether the row is the file of the tab the list was opened from, which it marks.
    /// </summary>
    public bool IsCurrent { get; init; }

    /// <summary>
    /// Gets a value indicating whether the row is a folder, which shows a folder icon rather than a page.
    /// </summary>
    public bool IsFolder => this.Folder is not null;
}
