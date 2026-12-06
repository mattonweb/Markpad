namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A folder reader that lists invented folders from memory, and lists any other folder as missing.
/// </summary>
internal sealed class FakeFolderReader : IFolderReader
{
    #region Properties

    /// <summary>
    /// Gets the listing of each folder the reader knows.
    /// </summary>
    public Dictionary<FolderPath, FolderListing> Listings { get; } = [];

    #endregion Properties

    #region Public Methods

    /// <inheritdoc/>
    public Task<FolderListing?> ListAsync(FolderPath folder, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(this.Listings.GetValueOrDefault(folder));
    }

    #endregion Public Methods
}
