namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying that <see cref="TabPresenter"/> leaves the page showing the tab it was asked for
/// last, however long the page takes to take a tab's text.
/// </summary>
[TestClass]
public sealed class TabPresenterTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a tab whose text the page is still taking is not selected once another tab has been
    /// presented after it, so the page shows the newer tab, as at a start that restores two tabs and is given the same
    /// two files on the command line.
    /// </summary>
    /// <returns>A task that completes when both tabs are presented.</returns>
    [TestMethod]
    public async Task PresentAsync_NewerTabPresentedDuringLoad_LeavesTheNewerTabSelected()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabPresenter presenter = Create(page);
        TabSnapshot frost = Snapshot("frost-dates.txt");
        TabSnapshot seeds = Snapshot("seed-order.txt");
        _ = await presenter.PresentAsync(seeds);
        TaskCompletionSource ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.Loading = ready.Task;

        // Act (When)
        Task<RenderedDocument?> older = presenter.PresentAsync(frost);
        _ = await presenter.PresentAsync(seeds);
        ready.SetResult();
        _ = await older;

        // Assert (Then)
        Assert.AreEqual(
            seeds.Id,
            page.Selected[^1],
            "The page should be left showing the tab presented last, not the one whose text arrived late.");
    }

    /// <summary>
    /// Unit test to verify that a tab whose text the page takes slowly is still selected when nothing was presented
    /// after it.
    /// </summary>
    /// <returns>A task that completes when the tab is presented.</returns>
    [TestMethod]
    public async Task PresentAsync_SlowLoadAndNothingNewer_SelectsTheTab()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabPresenter presenter = Create(page);
        TabSnapshot frost = Snapshot("frost-dates.txt");
        TaskCompletionSource ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.Loading = ready.Task;

        // Act (When)
        Task<RenderedDocument?> presented = presenter.PresentAsync(frost);
        ready.SetResult();
        _ = await presented;

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { frost.Id },
            page.Selected,
            "The tab should be selected once its text has reached the page.");
    }

    /// <summary>
    /// Unit test to verify that a tab moved from another window brings its undo history to the page with its text,
    /// once: a later load, after a reload, starts the history again.
    /// </summary>
    /// <returns>A task that completes when the tab is presented twice.</returns>
    [TestMethod]
    public async Task PresentAsync_MovedTab_HandsTheHistoryOnce()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        TabPresenter presenter = Create(page);
        TabSnapshot frost = Snapshot("frost-dates.txt");
        EditHistory history = new EditHistory { Version = frost.Version, Json = "{\"length\":26}" };
        presenter.KeepHistory(frost.Id, history);

        // Act (When)
        _ = await presenter.PresentAsync(frost);
        presenter.Invalidate(frost.Id);
        _ = await presenter.PresentAsync(frost);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new (TabId, EditHistory?)[] { (frost.Id, history), (frost.Id, null) },
            page.Loads,
            "The history should reach the page with the moved tab's text, and only the first time.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the presenter, with a renderer and settings that plain-text tabs never use.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The presenter.</returns>
    private static TabPresenter Create(RecordingPage page)
    {
        UnusedSettings settings = new UnusedSettings();
        return new TabPresenter(page, new DocumentRenderer(new UnusedRenderer(), settings), settings);
    }

    /// <summary>
    /// Makes a loaded plain-text tab of an invented file.
    /// </summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The tab.</returns>
    private static TabSnapshot Snapshot(string name)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = new DocumentPath(@"C:\garden\" + name),
            Text = new SessionText("Sow broad beans in March.\n"),
            Version = new TextVersion(1),
            Mode = TabMode.PlainText,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion Private Methods

    /// <summary>
    /// A renderer plain-text tabs never reach.
    /// </summary>
    private sealed class UnusedRenderer : IMarkdownRenderer
    {
        /// <inheritdoc/>
        public RenderedDocument Render(MarkdownSource source, DocumentLocation? location, RenderOptions options) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// Settings plain-text tabs never read.
    /// </summary>
    private sealed class UnusedSettings : ISettingsStore
    {
        /// <inheritdoc/>
        public event EventHandler? Changed
        {
            add
            {
                // These settings never change.
            }

            remove
            {
                // These settings never change.
            }
        }

        /// <inheritdoc/>
        public AppSettings Current => throw new NotSupportedException();

        /// <inheritdoc/>
        public SettingsLoad Load() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsSaveStatus> SaveAsync(
            AppSettings settings,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
