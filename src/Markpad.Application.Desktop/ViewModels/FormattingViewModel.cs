namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The formatting toolbar: each button sends a command to the page, which changes the Markdown in the editor
/// (PRD LIVE-7), and its block format list shows the kind of line the cursor is on, normal text or a heading, and
/// changes it. The toolbar shows only while the selected tab is in Live Preview or Source mode. Pastes, dropped images
/// and images picked with the Image button come here too, since each inserts Markdown at the cursor the same way: a
/// saved image's link (PRD IMG-9), or pasted HTML written as Markdown (docs/SDD.md section 4.5).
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
    /// Asks the user for an image to insert, starting in a folder, and reads it.
    /// </summary>
    private readonly Func<string?, Task<PickedImage?>> _pickImage;

    /// <summary>
    /// Saves pasted, dropped and picked images.
    /// </summary>
    private readonly IAttachments _attachments;

    /// <summary>
    /// Writes pasted HTML as Markdown.
    /// </summary>
    private readonly IHtmlConverter _converter;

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
    /// <param name="bars">The tab strip, whose selected tab the commands act on, and the notice bar, which says why an
    /// image was not inserted.</param>
    /// <param name="pickImage">Asks the user for an image to insert, starting in a folder, and reads it.</param>
    /// <param name="attachments">Saves pasted, dropped and picked images.</param>
    /// <param name="converter">Writes pasted HTML as Markdown.</param>
    public FormattingViewModel(
        IDocumentPage page,
        WindowBars bars,
        Func<string?, Task<PickedImage?>> pickImage,
        IAttachments attachments,
        IHtmlConverter converter)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(pickImage);
        ArgumentNullException.ThrowIfNull(attachments);
        ArgumentNullException.ThrowIfNull(converter);
        this._page = page;
        this._tabs = bars.Tabs;
        this._notice = bars.Notice;
        this._pickImage = pickImage;
        this._attachments = attachments;
        this._converter = converter;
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

    /// <summary>
    /// Gets the formats the cursor is in, as the page last reported them for the selected tab. Their buttons show as
    /// on. CommunityToolkit.Mvvm's source generator requires the partial property.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBold), nameof(IsItalic), nameof(IsCode), nameof(IsBulletList))]
    [NotifyPropertyChangedFor(nameof(IsNumberedList), nameof(IsTaskList), nameof(IsQuote))]
    public partial ActiveFormats Formats { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the cursor is in bold text.
    /// </summary>
    public bool IsBold => this.Formats.HasFlag(ActiveFormats.Bold);

    /// <summary>
    /// Gets a value indicating whether the cursor is in italic text.
    /// </summary>
    public bool IsItalic => this.Formats.HasFlag(ActiveFormats.Italic);

    /// <summary>
    /// Gets a value indicating whether the cursor is in inline code.
    /// </summary>
    public bool IsCode => this.Formats.HasFlag(ActiveFormats.Code);

    /// <summary>
    /// Gets a value indicating whether the cursor is on an item of a bullet list.
    /// </summary>
    public bool IsBulletList => this.Formats.HasFlag(ActiveFormats.BulletList);

    /// <summary>
    /// Gets a value indicating whether the cursor is on an item of a numbered list.
    /// </summary>
    public bool IsNumberedList => this.Formats.HasFlag(ActiveFormats.NumberedList);

    /// <summary>
    /// Gets a value indicating whether the cursor is on a task.
    /// </summary>
    public bool IsTaskList => this.Formats.HasFlag(ActiveFormats.TaskList);

    /// <summary>
    /// Gets a value indicating whether the cursor is on a quote's line.
    /// </summary>
    public bool IsQuote => this.Formats.HasFlag(ActiveFormats.Quote);

    #endregion Public Properties

    #region Public Methods

    /// <summary>
    /// Shows the kind of line the cursor is on and the formats it is in, when the page reports them for the selected
    /// tab.
    /// </summary>
    /// <param name="block">The page's report.</param>
    public void ShowBlock(BlockReported block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (this._tabs.SelectedTab?.Id != block.Tab)
        {
            return;
        }

        this.Formats = block.Formats;
        BlockFormatItem? shown = Blocks.FirstOrDefault(item => item.Command == block.Format);
        if (shown is not null && shown != this._block)
        {
            this._block = shown;
            this.OnPropertyChanged(nameof(this.BlockFormat));
        }
    }

    /// <summary>
    /// Inserts what the user pasted, dropped or asked for at the tab's cursor: an image's or a file's link, or pasted
    /// HTML as Markdown. An image asked for in the right-click menu is picked first, as the toolbar's Image button does.
    /// </summary>
    /// <param name="message">
    /// The page's <see cref="ImageInserted"/>, <see cref="FilesDropped"/>, <see cref="HtmlPasted"/> or
    /// <see cref="ImagePickRequested"/> message.
    /// </param>
    /// <returns>A task that completes when the page has the Markdown.</returns>
    public Task PasteAsync(PageMessage message)
    {
        return message switch
        {
            ImageInserted image =>
                this.InsertImageAsync(image.Tab, image.FileName, image.Content),
            FilesDropped dropped =>
                this.InsertDroppedAsync(dropped),
            HtmlPasted html =>
                this.InsertHtmlAsync(html),
            ImagePickRequested request =>
                this.InsertPickedAsync(request.Tab),
            _ =>
                Task.CompletedTask,
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Saves an image the user pasted, dropped or picked, then inserts its link at the tab's cursor, or says why not.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="fileName">The file's name, or <see langword="null"/> for a pasted image.</param>
    /// <param name="content">The image's bytes.</param>
    /// <returns>A task that completes when the page has the link.</returns>
    private async Task InsertImageAsync(TabId tab, string? fileName, byte[] content)
    {
        AttachOutcome outcome = await this._attachments.AttachAsync(tab, fileName, content).ConfigureAwait(true);
        await this.InsertLinkAsync(tab, outcome).ConfigureAwait(true);
    }

    /// <summary>
    /// Links each file the user dropped, in the order dropped: where it is when it is already the document's, and
    /// from a copy in the attachment folder otherwise (PRD IMG-11).
    /// </summary>
    /// <param name="dropped">The page's message, with the files' paths.</param>
    /// <returns>A task that completes when the page has every link.</returns>
    private async Task InsertDroppedAsync(FilesDropped dropped)
    {
        foreach (DocumentPath file in dropped.Files)
        {
            AttachOutcome outcome = await this._attachments.LinkAsync(dropped.Tab, file).ConfigureAwait(true);
            await this.InsertLinkAsync(dropped.Tab, outcome).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Inserts a saved or linked file's Markdown at the tab's cursor, or says why there is none: an image on a line of
    /// its own with the cursor below it, so it shows at once, and any other file's link in the text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="outcome">How saving or linking went.</param>
    /// <returns>A task that completes when the page has the link.</returns>
    private async Task InsertLinkAsync(TabId tab, AttachOutcome outcome)
    {
        if (outcome.Status != AttachStatus.Attached)
        {
            this._notice.Show(Notices.Attach(outcome.Status));
            return;
        }

        Task inserted = outcome.IsImage
            ? this._page.InsertImageAsync(tab, outcome.Markdown)
            : this._page.InsertTextAsync(tab, outcome.Markdown);
        await inserted.ConfigureAwait(true);
    }

    /// <summary>
    /// Asks the user for an image, starting in the document's folder, then saves it and inserts its link at the
    /// cursor. A tab that has never been saved has no folder to save the image beside, so it is told so first.
    /// </summary>
    /// <param name="tab">The tab, which must be the selected one in Live Preview or Source mode.</param>
    /// <returns>A task that completes when the page has the link, or the user cancelled.</returns>
    private async Task InsertPickedAsync(TabId tab)
    {
        if (this._tabs.SelectedTab is not { IsEditable: true } selected || selected.Id != tab)
        {
            return;
        }

        if (selected.Snapshot.Path is not { } document)
        {
            this._notice.Show(Notices.Attach(AttachStatus.Untitled));
            return;
        }

        PickedImage? image = await this.ReadPickedAsync(Path.GetDirectoryName(document.Value)).ConfigureAwait(true);
        if (image is not null)
        {
            await this.InsertImageAsync(tab, image.FileName, image.Content).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Asks the user for an image and reads it, or says why it could not be read.
    /// </summary>
    /// <param name="folder">The folder the dialog starts in.</param>
    /// <returns>The image, or <see langword="null"/> when the user cancelled or it could not be read.</returns>
    private async Task<PickedImage?> ReadPickedAsync(string? folder)
    {
        try
        {
            return await this._pickImage(folder).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._notice.Show(Notices.ImageUnread);
            return null;
        }
    }

    /// <summary>
    /// Asks the user for an image to insert at the selected tab's cursor: the toolbar's Image button.
    /// </summary>
    /// <returns>A task that completes when the page has the link, or the user cancelled.</returns>
    [RelayCommand]
    private async Task PickImageAsync()
    {
        if (this._tabs.SelectedTab is { } tab)
        {
            await this.InsertPickedAsync(tab.Id).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Writes pasted HTML as Markdown, away from the window's thread since a large paste takes a moment, and inserts it
    /// at the tab's cursor, on lines of its own unless it is one paragraph; or inserts the paste's plain text when the
    /// HTML holds no formatting.
    /// </summary>
    /// <param name="pasted">The paste.</param>
    /// <returns>A task that completes when the page has the text.</returns>
    private async Task InsertHtmlAsync(HtmlPasted pasted)
    {
        PastedMarkdown? markdown = await Task.Run(() => this._converter.ToMarkdown(pasted.Html)).ConfigureAwait(true);
        if (markdown is null || markdown.IsInline)
        {
            await this._page.InsertTextAsync(pasted.Tab, markdown?.Markdown.Value ?? pasted.Text).ConfigureAwait(true);
            return;
        }

        await this._page.InsertBlocksAsync(pasted.Tab, markdown.Markdown.Value).ConfigureAwait(true);
    }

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
    /// Inserts a table of the size the toolbar's size picker chose at the selected tab's cursor, while it is in Live
    /// Preview or Source mode.
    /// </summary>
    /// <param name="size">The table's size.</param>
    /// <returns>A task that completes when the page has the table.</returns>
    [RelayCommand]
    private async Task InsertTableAsync(TableSize size)
    {
        if (this._tabs.SelectedTab is { IsEditable: true } tab)
        {
            await this._page.InsertTableAsync(tab.Id, size).ConfigureAwait(true);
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
