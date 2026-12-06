namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The folder list, which a click on one of the document bar's folders shows in place of the page: the folder's
/// folders, then its files, each by name. A folder's row lists that folder, and a file's row opens it in a tab, or
/// selects the tab that already shows it. Selecting a tab, or clicking the selected one, shows the page again.
/// </summary>
internal sealed partial class FolderViewModel : ObservableObject
{
    /// <summary>
    /// The tab strip, whose selected tab's file the list marks, and whose selection shows the page again.
    /// </summary>
    private readonly TabStripViewModel _tabs;

    /// <summary>
    /// Lists folders.
    /// </summary>
    private readonly IFolderReader _reader;

    /// <summary>
    /// Opens a file in a tab, or selects the tab that shows it.
    /// </summary>
    private readonly Func<DocumentPath, Task> _open;

    /// <summary>
    /// The folder being listed, so a listing that finishes after another was asked for, or after the list closed,
    /// is dropped.
    /// </summary>
    private FolderPath? _listing;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderViewModel"/> class.
    /// </summary>
    /// <param name="tabs">The tab strip.</param>
    /// <param name="reader">Lists folders.</param>
    /// <param name="open">Opens a file in a tab, or selects the tab that shows it.</param>
    public FolderViewModel(TabStripViewModel tabs, IFolderReader reader, Func<DocumentPath, Task> open)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(open);
        this._tabs = tabs;
        this._reader = reader;
        this._open = open;
        tabs.SelectionChanged += (_, _) => this.Close();
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets a value indicating whether the list is shown in place of the page. CommunityToolkit.Mvvm's source
    /// generator requires the partial properties.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CloseCommand))]
    public partial bool IsOpen { get; private set; }

    /// <summary>
    /// Gets the folder the listed folder is in, which the document bar shows before its name as a link that goes up,
    /// or none for a drive.
    /// </summary>
    [ObservableProperty]
    public partial ImmutableArray<FolderCrumb> Parents { get; private set; } = [];

    /// <summary>
    /// Gets the listed folder's name, which the document bar shows as its title.
    /// </summary>
    [ObservableProperty]
    public partial string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the rows: the folders first, then the files, each by name.
    /// </summary>
    [ObservableProperty]
    public partial ImmutableArray<FolderEntryViewModel> Entries { get; private set; } = [];

    /// <summary>
    /// Gets what the list says instead of rows: that the folder is empty, or cannot be listed.
    /// </summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Shows the page again, in place of the list. The command, which Escape runs, can run only while the list is
    /// shown, so Escape does nothing else's work.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsOpen))]
    public void Close()
    {
        this._listing = null;
        this.IsOpen = false;
        this.Entries = [];
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes a crumb a link, for the folder above the listed one, which goes up.
    /// </summary>
    /// <param name="crumb">The crumb.</param>
    /// <returns>The same folder, as a link.</returns>
    private static FolderCrumb LinkTo(FolderCrumb crumb)
    {
        return new FolderCrumb { Name = crumb.Name, Folder = crumb.Folder, IsLink = true };
    }

    /// <summary>
    /// Writes a listing as rows, the folders first, each group by name as Explorer orders them.
    /// </summary>
    /// <param name="listing">The listing.</param>
    /// <param name="current">The file of the tab the list was opened from, which its row marks.</param>
    /// <returns>The rows.</returns>
    private static ImmutableArray<FolderEntryViewModel> RowsOf(FolderListing listing, DocumentPath? current)
    {
        IEnumerable<FolderEntryViewModel> folders = listing.Folders
            .Select(static folder => new FolderEntryViewModel { Name = Path.GetFileName(folder.Value), Folder = folder })
            .OrderBy(static row => row.Name, StringComparer.CurrentCultureIgnoreCase);
        IEnumerable<FolderEntryViewModel> files = listing.Files
            .Select(file => new FolderEntryViewModel
            {
                Name = Path.GetFileName(file.Value),
                File = file,
                IsCurrent = string.Equals(file.Value, current?.Value, StringComparison.OrdinalIgnoreCase),
            })
            .OrderBy(static row => row.Name, StringComparer.CurrentCultureIgnoreCase);
        return folders.Concat(files).ToImmutableArray();
    }

    /// <summary>
    /// Writes what the list says instead of rows.
    /// </summary>
    /// <param name="listing">The listing, or <see langword="null"/> when the folder could not be listed.</param>
    /// <returns>The message, or an empty string when there are rows to show.</returns>
    private static string MessageFor(FolderListing? listing)
    {
        if (listing is null)
        {
            return "Markpad cannot list this folder: it is missing, or Windows did not allow it.";
        }

        return listing.Folders.IsEmpty && listing.Files.IsEmpty ? "This folder is empty." : string.Empty;
    }

    /// <summary>
    /// Lists one of the document bar's folders.
    /// </summary>
    /// <param name="crumb">The folder.</param>
    /// <returns>A task that completes when the folder is listed.</returns>
    [RelayCommand]
    private Task ShowAsync(FolderCrumb crumb)
    {
        ArgumentNullException.ThrowIfNull(crumb);
        return this.ListAsync(crumb.Folder);
    }

    /// <summary>
    /// Acts on a row: lists a folder, or opens a file and shows its tab.
    /// </summary>
    /// <param name="entry">The row.</param>
    /// <returns>A task that completes when the folder is listed or the file's tab is shown.</returns>
    [RelayCommand]
    private async Task OpenEntryAsync(FolderEntryViewModel entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.Folder is { } folder)
        {
            await this.ListAsync(folder).ConfigureAwait(true);
            return;
        }

        if (entry.File is { } file)
        {
            this.Close();
            await this._open(file).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Shows the list of a folder: its path in the document bar at once, and its rows once Windows has listed it.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>A task that completes when the rows are shown.</returns>
    private async Task ListAsync(FolderPath folder)
    {
        ImmutableArray<FolderCrumb> whole = Breadcrumbs.Whole(folder);
        this._listing = folder;
        this.Parents = whole.Length < 2 ? [] : [LinkTo(whole[^2])];
        this.Name = whole[^1].Name;
        this.Entries = [];
        this.Message = string.Empty;
        this.IsOpen = true;
        FolderListing? listing = await this._reader.ListAsync(folder).ConfigureAwait(true);
        if (this._listing != folder)
        {
            return;
        }

        this.Entries = listing is null ? [] : RowsOf(listing, this._tabs.SelectedTab?.Snapshot.Path);
        this.Message = MessageFor(listing);
    }

    #endregion Private Methods
}
