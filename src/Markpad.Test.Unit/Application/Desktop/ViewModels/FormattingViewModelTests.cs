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
/// the cursor is on and changes it.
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
        HtmlConverterStub converter = new HtmlConverterStub();
        return new FormattingViewModel(page, strip, new UnusedAttachments(), converter, new NoticeBarViewModel());
    }

    /// <summary>
    /// Creates a new untitled tab in Live Preview.
    /// </summary>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot()
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = null,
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
    /// A document page that records the formatting commands it is sent and does nothing else.
    /// </summary>
    private sealed class RecordingPage : IDocumentPage
    {
        /// <inheritdoc/>
        public event EventHandler<PageMessage>? MessageReceived
        {
            add
            {
                // This page sends no messages.
            }

            remove
            {
                // This page sends no messages.
            }
        }

        /// <summary>
        /// Gets the commands sent, with their tabs, in order.
        /// </summary>
        public List<(TabId Tab, FormatCommand Command)> Commands { get; } = [];

        /// <summary>
        /// Gets the text inserted, with its tabs and whether it was inserted as blocks, in order.
        /// </summary>
        public List<(TabId Tab, string Text, bool Blocks)> Inserted { get; } = [];

        /// <inheritdoc/>
        public Task RunCommandAsync(TabId tab, FormatCommand command)
        {
            this.Commands.Add((tab, command));
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task ShowAsync(TabId tab, DocumentVersion version, HtmlFragment body) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task ShowMapAsync(TabId tab, TextVersion version, LivePreviewMap map) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task RevealAsync(TabId tab, SourceOffset position) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task LoadAsync(TabSnapshot tab, PageMode mode) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task SelectAsync(TabId tab, PageMode mode) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task InsertTextAsync(TabId tab, string text)
        {
            this.Inserted.Add((tab, text, false));
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task InsertBlocksAsync(TabId tab, string text)
        {
            this.Inserted.Add((tab, text, true));
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task CloseAsync(TabId tab) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task FlushAsync(TabId tab) => Task.CompletedTask;

        /// <inheritdoc/>
        public Task<bool> PrepareToPrintAsync(string title, HtmlFragment body) => Task.FromResult(false);

        /// <inheritdoc/>
        public bool ShowPrintDialog() => false;

        /// <inheritdoc/>
        public Task<bool> PrintToPdfAsync(DocumentPath target) => Task.FromResult(false);
    }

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
    /// Attachments these tests never use.
    /// </summary>
    private sealed class UnusedAttachments : IAttachments
    {
        /// <inheritdoc/>
        public Task<AttachOutcome> AttachAsync(
            TabId tab,
            string? fileName,
            byte[] content,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("These tests attach no images.");
        }
    }
}
