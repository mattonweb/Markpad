namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One folder in the document bar's breadcrumbs: the name it shows, the folder it is, and whether a click lists it.
/// </summary>
internal sealed record FolderCrumb
{
    /// <summary>
    /// Gets the folder's name, or a drive's name without its separator, as <c>C:</c>.
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets the folder.
    /// </summary>
    required public FolderPath Folder { get; init; }

    /// <summary>
    /// Gets a value indicating whether a click lists the folder. Only the nearest folder is a link: the one the file
    /// is in, or the one the listed folder is in.
    /// </summary>
    public bool IsLink { get; init; }
}
