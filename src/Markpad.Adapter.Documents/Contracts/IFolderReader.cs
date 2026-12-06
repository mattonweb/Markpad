namespace Markpad.Adapter.Documents.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Lists what a folder holds, for the folder list the document bar's breadcrumbs open.
/// </summary>
public interface IFolderReader
{
    /// <summary>
    /// Lists the folders and files directly in a folder. Hidden ones are listed, as Markpad opens files in hidden
    /// folders like any other (PRD OPEN-12); the ones Windows marks as system files, such as <c>desktop.ini</c>, are
    /// not.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">A token that stops the listing.</param>
    /// <returns>
    /// What the folder holds, or <see langword="null"/> when it is missing or Windows refused to list it.
    /// </returns>
    Task<FolderListing?> ListAsync(FolderPath folder, CancellationToken cancellationToken = default);
}
