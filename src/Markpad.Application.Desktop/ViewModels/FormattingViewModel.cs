namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The formatting toolbar: each button sends a command to the page, which changes the Markdown in the editor
/// (PRD LIVE-7). The toolbar shows only while the selected tab is in Live Preview or Source mode. Pasted and dropped
/// images come here too, since saving one inserts Markdown the same way (PRD IMG-9).
/// </summary>
internal sealed partial class FormattingViewModel : ObservableObject
{
    /// <summary>
    /// The document page.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// The tab strip, whose selected tab the commands act on.
    /// </summary>
    private readonly TabStripViewModel _tabs;

    /// <summary>
    /// Saves pasted and dropped images.
    /// </summary>
    private readonly IAttachments _attachments;

    /// <summary>
    /// Says why an image was not saved.
    /// </summary>
    private readonly NoticeBarViewModel _notice;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FormattingViewModel"/> class.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="tabs">The tab strip, whose selected tab the commands act on.</param>
    /// <param name="attachments">Saves pasted and dropped images.</param>
    /// <param name="notice">Says why an image was not saved.</param>
    public FormattingViewModel(
        IDocumentPage page,
        TabStripViewModel tabs,
        IAttachments attachments,
        NoticeBarViewModel notice)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(attachments);
        ArgumentNullException.ThrowIfNull(notice);
        this._page = page;
        this._tabs = tabs;
        this._attachments = attachments;
        this._notice = notice;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Saves an image the user pasted or dropped, then inserts its link at the tab's cursor, or says why not.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>A task that completes when the page has the link.</returns>
    public async Task InsertImageAsync(ImageInserted image)
    {
        ArgumentNullException.ThrowIfNull(image);
        AttachOutcome outcome = await this._attachments.AttachAsync(image.Tab, image.FileName, image.Content)
            .ConfigureAwait(true);
        if (outcome.Status != AttachStatus.Attached)
        {
            this._notice.Show(Notices.Attach(outcome.Status));
            return;
        }

        await this._page.InsertTextAsync(image.Tab, outcome.Markdown).ConfigureAwait(true);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Sends a formatting command to the selected tab's editor.
    /// </summary>
    /// <param name="name">The command's name, as the toolbar's button gives it.</param>
    /// <returns>A task that completes when the page has the command.</returns>
    [RelayCommand]
    private async Task FormatAsync(string? name)
    {
        if (this._tabs.SelectedTab is { IsEditable: true } tab && Enum.TryParse(name, out FormatCommand command))
        {
            await this._page.RunCommandAsync(tab.Id, command).ConfigureAwait(true);
        }
    }

    #endregion Private Methods
}
