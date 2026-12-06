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
        formatting.ShowBlock(new BlockReported { Tab = tab.Id, Format = FormatCommand.Heading3 });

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
    /// Unit test to verify that a report for a tab that is not selected leaves the list as it was.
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
        formatting.ShowBlock(new BlockReported { Tab = other.Id, Format = FormatCommand.Heading1 });

        // Assert (Then)
        Assert.AreEqual(
            FormatCommand.Paragraph,
            formatting.BlockFormat?.Command,
            "The list should still show normal text.");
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
        return new FormattingViewModel(page, strip, new UnusedAttachments(), new NoticeBarViewModel());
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
        public Task InsertTextAsync(TabId tab, string text) => Task.CompletedTask;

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
