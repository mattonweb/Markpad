namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The formatting toolbar: each button sends a command to the page, which changes the Markdown in the editor
/// (PRD LIVE-7), and its block format list shows the kind of line the cursor is on, normal text or a heading, and
/// changes it. The toolbar shows only while the selected tab is in Live Preview or Source mode. Pasted and dropped
/// images come here too, since saving one inserts Markdown the same way (PRD IMG-9).
/// </summary>
internal sealed partial class FormattingViewModel : ObservableObject
{
    /// <summary>
    /// The block format list's entries, in order.
    /// </summary>
    private static readonly BlockFormatItem[] Blocks =
    [
        new BlockFormatItem { Command = Bridge.FormatCommand.Paragraph, Label = "Normal text" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading1, Label = "Heading 1" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading2, Label = "Heading 2" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading3, Label = "Heading 3" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading4, Label = "Heading 4" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading5, Label = "Heading 5" },
        new BlockFormatItem { Command = Bridge.FormatCommand.Heading6, Label = "Heading 6" },
    ];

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

    /// <summary>
    /// The kind of line the cursor is on, as the page last reported it or the user last chose it.
    /// </summary>
    private BlockFormatItem _block = Blocks[0];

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

    #region Public Properties

    /// <summary>
    /// Gets the block format list's entries: normal text, then headings 1 to 6.
    /// </summary>
    public static IReadOnlyList<BlockFormatItem> BlockFormats => Blocks;

    /// <summary>
    /// Gets or sets the kind of line the cursor is on. Choosing another in the list makes the selected lines that
    /// kind; the page's own reports change it without sending a command back.
    /// </summary>
    public BlockFormatItem? BlockFormat
    {
        get => this._block;
        set
        {
            if (value is not null && this.SetProperty(ref this._block, value))
            {
                _ = this.RunAsync(value.Command);
            }
        }
    }

    #endregion Public Properties

    #region Public Methods

    /// <summary>
    /// Shows the kind of line the cursor is on, when the page reports it for the selected tab.
    /// </summary>
    /// <param name="block">The page's report.</param>
    public void ShowBlock(BlockReported block)
    {
        ArgumentNullException.ThrowIfNull(block);
        BlockFormatItem? shown = Blocks.FirstOrDefault(item => item.Command == block.Format);
        if (shown is not null && this._tabs.SelectedTab?.Id == block.Tab && shown != this._block)
        {
            this._block = shown;
            this.OnPropertyChanged(nameof(this.BlockFormat));
        }
    }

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
        if (Enum.TryParse(name, out FormatCommand command))
        {
            await this.RunAsync(command).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Sends a formatting command to the selected tab's editor, while it is in Live Preview or Source mode.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>A task that completes when the page has the command.</returns>
    private async Task RunAsync(FormatCommand command)
    {
        if (this._tabs.SelectedTab is { IsEditable: true } tab)
        {
            await this._page.RunCommandAsync(tab.Id, command).ConfigureAwait(true);
        }
    }

    #endregion Private Methods
}
