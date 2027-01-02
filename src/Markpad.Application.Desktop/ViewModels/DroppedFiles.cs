namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// Opens the files dropped on the window in tabs (PRD OPEN-5): on its own controls, such as the start screen and the
/// tab strip, or on the page, whatever its mode but the Markdown editor's. A file dropped on that is linked instead
/// (<see cref="FormattingViewModel"/>, PRD IMG-11).
/// </summary>
internal sealed class DroppedFiles
{
    /// <summary>
    /// Opens a file in a tab, or selects the tab that shows it.
    /// </summary>
    private readonly Func<DocumentPath, Task> _open;

    /// <summary>
    /// Tells a folder from a file.
    /// </summary>
    private readonly IFolderReader _folders;

    /// <summary>
    /// The notice bar, which says that a folder does not open.
    /// </summary>
    private readonly NoticeBarViewModel _notice;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DroppedFiles"/> class, which opens the files dropped on the page
    /// from now on.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="open">Opens a file in a tab, or selects the tab that shows it.</param>
    /// <param name="folders">Tells a folder from a file.</param>
    /// <param name="notice">The notice bar.</param>
    public DroppedFiles(
        IDocumentPage page,
        Func<DocumentPath, Task> open,
        IFolderReader folders,
        NoticeBarViewModel notice)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(notice);
        this._open = open;
        this._folders = folders;
        this._notice = notice;
        page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Opens each dropped file in a tab, in the order dropped, so the last is the one shown.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <returns>A task that completes when each is open or the notice says why not.</returns>
    public async Task OpenAsync(IReadOnlyList<DocumentPath> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        foreach (DocumentPath file in files)
        {
            await this.OpenOneAsync(file).ConfigureAwait(true);
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Opens a dropped file, or says that a folder does not open.
    /// </summary>
    /// <param name="file">The file, or a folder.</param>
    /// <returns>A task that completes when it is open or the notice says why not.</returns>
    private async Task OpenOneAsync(DocumentPath file)
    {
        if (await this._folders.ListAsync(new FolderPath(file.Value)).ConfigureAwait(true) is not null)
        {
            this._notice.Show(Notices.Folder(file));
            return;
        }

        await this._open(file).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens the files the page reports were dropped on it.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        if (message is FilesOpened opened)
        {
            _ = this.OpenAsync(opened.Files);
        }
    }

    #endregion Private Methods
}
