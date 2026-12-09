namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="FormattingViewModel"/>'s block format list shows the kind of line
/// the cursor is on and changes it, and how pastes and picked images are inserted.
/// </summary>
[TestClass]
public sealed class FormattingViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that choosing a heading in the list sends its command to the selected tab.
    /// </summary>
    [TestMethod]
    public void BlockFormat_HeadingChosen_SendsCommandToSelectedTab()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        strip.SelectedTab = tab;
        FormattingViewModel formatting = Create(page, strip);

        // Act (When)
        formatting.BlockFormat = FormattingViewModel.BlockFormats[2];

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { (tab.Id, FormatCommand.Heading2) },
            page.Commands,
            "Choosing Heading 2 should send its command to the selected tab.");
    }

    /// <summary>
    /// Unit test to verify that the page's report for the selected tab shows in the list without sending a command.
    /// </summary>
    [TestMethod]
    public void ShowBlock_SelectedTab_ShowsWithoutSending()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        strip.SelectedTab = tab;
        FormattingViewModel formatting = Create(page, strip);
        List<string?> changed = [];
        formatting.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        // Act (When)
        formatting.ShowBlock(
            new BlockReported { Tab = tab.Id, Format = FormatCommand.Heading3, Formats = ActiveFormats.None });

        // Assert (Then)
        Assert.AreEqual(
            FormatCommand.Heading3,
            formatting.BlockFormat?.Command,
            "The list should show Heading 3.");
        CollectionAssert.AreEqual(
            new[] { nameof(FormattingViewModel.BlockFormat) },
            changed,
            "The list should be told once.");
        Assert.IsEmpty(
            page.Commands,
            "Showing the page's report should send nothing back.");
    }

    /// <summary>
    /// Unit test to verify that a report for a tab that is not selected leaves the list and the buttons as they were.
    /// </summary>
    [TestMethod]
    public void ShowBlock_OtherTab_KeepsShown()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel other = strip.Add(Snapshot());
        strip.SelectedTab = strip.Add(Snapshot());
        FormattingViewModel formatting = Create(page, strip);

        // Act (When)
        formatting.ShowBlock(
            new BlockReported { Tab = other.Id, Format = FormatCommand.Heading1, Formats = ActiveFormats.Bold });

        // Assert (Then)
        Assert.AreEqual(
            FormatCommand.Paragraph,
            formatting.BlockFormat?.Command,
            "The list should still show normal text.");
        Assert.IsFalse(
            formatting.IsBold,
            "Bold should still show as off.");
    }

    /// <summary>
    /// Unit test to verify that the formats the page reports for the selected tab show their buttons as on, and only
    /// those.
    /// </summary>
    [TestMethod]
    public void ShowBlock_Formats_ShowsTheirButtonsOn()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        strip.SelectedTab = tab;
        FormattingViewModel formatting = Create(new RecordingPage(), strip);
        ActiveFormats formats = ActiveFormats.Bold | ActiveFormats.Quote;

        // Act (When)
        formatting.ShowBlock(new BlockReported { Tab = tab.Id, Format = FormatCommand.Paragraph, Formats = formats });

        // Assert (Then)
        bool[] shown =
        [
            formatting.IsBold,
            formatting.IsItalic,
            formatting.IsCode,
            formatting.IsBulletList,
            formatting.IsNumberedList,
            formatting.IsTaskList,
            formatting.IsQuote,
        ];
        CollectionAssert.AreEqual(
            new[] { true, false, false, false, false, false, true },
            shown,
            "Only Bold and Quote should show as on.");
    }

    /// <summary>
    /// Unit test to verify that pasted HTML with formatting is inserted as the Markdown it was written as.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PasteAsync_FormattedHtml_InsertsMarkdown()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        FormattingViewModel formatting = Create(page, strip);
        HtmlPasted pasted = new HtmlPasted { Tab = tab.Id, Html = new PastedHtml("<b>Beans</b>"), Text = "Beans" };

        // Act (When)
        await formatting.PasteAsync(pasted);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { (tab.Id, "**Beans**", false) },
            page.Inserted,
            "The Markdown the HTML was written as should be inserted at the cursor in the pasted tab.");
    }

    /// <summary>
    /// Unit test to verify that pasted HTML written as Markdown blocks is inserted as blocks, on lines of their own.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PasteAsync_HtmlBlocks_InsertsBlocks()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        FormattingViewModel formatting = Create(page, strip);
        HtmlPasted pasted = new HtmlPasted { Tab = tab.Id, Html = new PastedHtml("<h2>Beds</h2>"), Text = "Beds" };

        // Act (When)
        await formatting.PasteAsync(pasted);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { (tab.Id, "## Beds", true) },
            page.Inserted,
            "The heading should be inserted as a block.");
    }

    /// <summary>
    /// Unit test to verify that pasted HTML with no formatting is inserted as the paste's plain text.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PasteAsync_UnformattedHtml_InsertsPlainText()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot());
        FormattingViewModel formatting = Create(page, strip);
        HtmlPasted pasted = new HtmlPasted
        {
            Tab = tab.Id,
            Html = new PastedHtml("<span>  rows</span>"),
            Text = "  rows",
        };

        // Act (When)
        await formatting.PasteAsync(pasted);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { (tab.Id, "  rows", false) },
            page.Inserted,
            "The plain text should be inserted as it was copied.");
    }

    /// <summary>
    /// Unit test to verify that the Image button links the image the user picks where it is, without saving a copy.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PickImageCommand_ImageChosen_InsertsLinkWhereItIs()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        WindowBars bars = Bars();
        TabViewModel tab = bars.Tabs.Add(Snapshot(new DocumentPath(@"C:\garden\plan.md")));
        bars.Tabs.SelectedTab = tab;
        RecordingAttachments attachments = new RecordingAttachments();
        List<string?> folders = [];
        DocumentPath image = new DocumentPath(@"C:\garden\beds.png");
        FormattingViewModel formatting = Create(page, bars, attachments, folder =>
        {
            folders.Add(folder);
            return Task.FromResult<DocumentPath?>(image);
        });

        // Act (When)
        await formatting.PickImageCommand.ExecuteAsync(null);

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { @"C:\garden" }, folders, "The dialog should start in the document's folder.");
        Assert.IsEmpty(attachments.Attached, "No copy should be saved.");
        CollectionAssert.AreEqual(new[] { (tab.Id, image) }, attachments.Linked, "The picked file should be linked.");
        CollectionAssert.AreEqual(
            new[] { (tab.Id, RecordingAttachments.Markdown) },
            page.Images,
            "The image's link should be inserted on a line of its own at the cursor.");
    }

    /// <summary>
    /// Unit test to verify that files dropped with their paths are each linked where they are, in the order dropped.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PasteAsync_FilesDropped_LinksEachWhereItIs()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        WindowBars bars = Bars();
        TabViewModel tab = bars.Tabs.Add(Snapshot(new DocumentPath(@"C:\garden\plan.md")));
        RecordingAttachments attachments = new RecordingAttachments();
        FormattingViewModel formatting = Create(page, bars, attachments, Unpicked);
        DocumentPath first = new DocumentPath(@"C:\garden\beds.png");
        DocumentPath second = new DocumentPath(@"C:\downloads\rows.png");

        // Act (When)
        await formatting.PasteAsync(new FilesDropped { Tab = tab.Id, Files = [first, second] });

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { (tab.Id, first), (tab.Id, second) },
            attachments.Linked,
            "Each dropped file should be linked, in order.");
        Assert.HasCount(2, page.Images, "Each link should be inserted.");
    }

    /// <summary>
    /// Unit test to verify that cancelling the Image button's dialog changes nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PickImageCommand_Cancelled_InsertsNothing()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        WindowBars bars = Bars();
        bars.Tabs.SelectedTab = bars.Tabs.Add(Snapshot(new DocumentPath(@"C:\garden\plan.md")));
        RecordingAttachments attachments = new RecordingAttachments();
        FormattingViewModel formatting = Create(page, bars, attachments, _ => Task.FromResult<DocumentPath?>(null));

        // Act (When)
        await formatting.PickImageCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.IsEmpty(attachments.Attached, "Nothing should be saved.");
        Assert.IsEmpty(page.Inserted, "Nothing should be inserted.");
    }

    /// <summary>
    /// Unit test to verify that the Image button in a tab that was never saved says to save it, without a dialog.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PickImageCommand_UntitledTab_SaysToSaveFirst()
    {
        // Arrange (Given)
        WindowBars bars = Bars();
        bars.Tabs.SelectedTab = bars.Tabs.Add(Snapshot());
        FormattingViewModel formatting = Create(new RecordingPage(), bars, new RecordingAttachments(), Unpicked);

        // Act (When)
        await formatting.PickImageCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.AreEqual(
            Notices.Attach(AttachStatus.Untitled),
            bars.Notice.Message,
            "The notice bar should say to save the document first.");
    }

    /// <summary>
    /// Unit test to verify that Image in the right-click menu of a tab that is not selected any more picks nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PasteAsync_ImageRequestedForOtherTab_PicksNothing()
    {
        // Arrange (Given)
        WindowBars bars = Bars();
        TabViewModel other = bars.Tabs.Add(Snapshot(new DocumentPath(@"C:\garden\other.md")));
        bars.Tabs.SelectedTab = bars.Tabs.Add(Snapshot(new DocumentPath(@"C:\garden\plan.md")));
        FormattingViewModel formatting = Create(new RecordingPage(), bars, new RecordingAttachments(), Unpicked);

        // Act (When)
        await formatting.PasteAsync(new ImagePickRequested { Tab = other.Id });

        // Assert (Then)
        Assert.AreEqual(string.Empty, bars.Notice.Message, "Nothing should happen for a tab that is not shown.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates the toolbar's view model over a page and a tab strip.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="strip">The tab strip.</param>
    /// <returns>The view model.</returns>
    private static FormattingViewModel Create(RecordingPage page, TabStripViewModel strip)
    {
        WindowBars bars = new WindowBars { Tabs = strip, Notice = new NoticeBarViewModel(_ => Task.FromResult(true)) };
        return Create(page, bars, new RecordingAttachments(), Unpicked);
    }

    /// <summary>
    /// Creates the toolbar's view model over a page, the window's bars, attachments and an image dialog.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="bars">The tab strip and the notice bar.</param>
    /// <param name="attachments">The attachments.</param>
    /// <param name="pickImage">The image dialog.</param>
    /// <returns>The view model.</returns>
    private static FormattingViewModel Create(
        RecordingPage page,
        WindowBars bars,
        RecordingAttachments attachments,
        Func<string?, Task<DocumentPath?>> pickImage)
    {
        return new FormattingViewModel(page, bars, pickImage, attachments, new HtmlConverterStub());
    }

    /// <summary>
    /// Creates an empty tab strip and notice bar.
    /// </summary>
    /// <returns>The bars.</returns>
    private static WindowBars Bars()
    {
        return new WindowBars
        {
            Tabs = new TabStripViewModel(),
            Notice = new NoticeBarViewModel(_ => Task.FromResult(true)),
        };
    }

    /// <summary>
    /// An image dialog these tests never open.
    /// </summary>
    /// <param name="folder">The folder it would start in.</param>
    /// <returns>Never returns.</returns>
    private static Task<DocumentPath?> Unpicked(string? folder)
    {
        throw new AssertFailedException("The image dialog should not open.");
    }

    /// <summary>
    /// Creates a new untitled tab in Live Preview.
    /// </summary>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot()
    {
        return Snapshot(null);
    }

    /// <summary>
    /// Creates a new tab in Live Preview.
    /// </summary>
    /// <param name="path">The tab's file, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot(DocumentPath? path)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = path,
            Version = new TextVersion(1),
            Mode = TabMode.LivePreview,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion Private Methods

    /// <summary>
    /// A converter that writes <c>&lt;b&gt;</c> HTML as bold text and <c>&lt;h2&gt;</c> HTML as a heading, and finds no
    /// formatting in any other.
    /// </summary>
    private sealed class HtmlConverterStub : IHtmlConverter
    {
        /// <inheritdoc/>
        public PastedMarkdown? ToMarkdown(PastedHtml html)
        {
            string value = html.Value;
            int start = value.IndexOf('>', StringComparison.Ordinal) + 1;
            int end = value.LastIndexOf('<');
            string text = value[start..end];
            if (value.StartsWith("<b>", StringComparison.Ordinal))
            {
                return new PastedMarkdown { Markdown = new MarkdownSource("**" + text + "**"), IsInline = true };
            }

            return value.StartsWith("<h2>", StringComparison.Ordinal)
                ? new PastedMarkdown { Markdown = new MarkdownSource("## " + text), IsInline = false }
                : null;
        }
    }

    /// <summary>
    /// Attachments that record each image they are given and each file they link, and link every one as
    /// <see cref="Markdown"/> shows.
    /// </summary>
    private sealed class RecordingAttachments : IAttachments
    {
        /// <summary>
        /// The Markdown every image's link is written as.
        /// </summary>
        public const string Markdown = "![beds](beds.png)";

        /// <summary>
        /// The outcome every image and file gets.
        /// </summary>
        private static readonly AttachOutcome Outcome =
            new AttachOutcome { Status = AttachStatus.Attached, Markdown = Markdown, IsImage = true };

        /// <summary>
        /// Gets the images saved, with their tabs and their sizes, in order.
        /// </summary>
        public List<(TabId Tab, string? FileName, int Length)> Attached { get; } = [];

        /// <summary>
        /// Gets the files linked, with their tabs, in order.
        /// </summary>
        public List<(TabId Tab, DocumentPath File)> Linked { get; } = [];

        /// <inheritdoc/>
        public Task<AttachOutcome> AttachAsync(
            TabId tab,
            string? fileName,
            byte[] content,
            CancellationToken cancellationToken = default)
        {
            this.Attached.Add((tab, fileName, content.Length));
            return Task.FromResult(Outcome);
        }

        /// <inheritdoc/>
        public AttachOutcome Link(TabId tab, DocumentPath file)
        {
            this.Linked.Add((tab, file));
            return Outcome;
        }
    }
}
