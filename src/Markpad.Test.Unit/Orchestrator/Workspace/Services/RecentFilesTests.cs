namespace Markpad.Test.Unit.Orchestrator.Workspace.Services;

using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how the workspace keeps <see cref="RecentFiles"/>: each file opened or saved goes
/// to the front, a file found gone is forgotten, and the list survives a restart (PRD OPEN-5).
/// </summary>
[TestClass]
public sealed class RecentFilesTests
{
    /// <summary>
    /// The folder the invented notes live in.
    /// </summary>
    private const string Notes = @"C:\garden\notes\";

    /// <summary>
    /// The fake file system.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The workspace that records the files.
    /// </summary>
    private IWorkspace? _workspace;

    /// <summary>
    /// The list under test.
    /// </summary>
    private IRecentFiles? _recent;

    #region Public Methods

    /// <summary>
    /// Builds the workspace over a fake file system holding twelve invented notes before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        for (int index = 1; index <= 12; index++)
        {
            this._fileSystem.AddFile(Notes + $"bed-{index}.md", new MockFileData($"Bed {index}\r\n"));
        }

        this._provider = WorkspaceTestHost.CreateProvider(
            this._fileSystem,
            new FakeTimeProvider(),
            new FakeDocumentWatcher());
        this._workspace = this._provider.GetRequiredService<IWorkspace>();
        this._recent = this._provider.GetRequiredService<IRecentFiles>();
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    /// <summary>
    /// Unit test to verify that opening files puts each at the front, and opening one again moves it back there
    /// rather than listing it twice.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_ThreeFiles_MostRecentFirst()
    {
        // Arrange (Given)
        await this.OpenAsync(1);
        await this.OpenAsync(2);

        // Act (When)
        await this.OpenAsync(1);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Note(1), Note(2) },
            this._recent!.Files.ToArray(),
            "The file opened last should be first, and listed once.");
    }

    /// <summary>
    /// Unit test to verify that the list keeps the ten most recent files.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TwelveFiles_KeepsTen()
    {
        // Arrange (Given)
        int count = 12;

        // Act (When)
        for (int index = 1; index <= count; index++)
        {
            await this.OpenAsync(index);
        }

        // Assert (Then)
        Assert.HasCount(
            RecentFiles.Capacity,
            this._recent!.Files,
            "The list should keep ten files.");
        Assert.AreEqual(
            Note(12),
            this._recent.Files[0],
            "The last file opened should be first.");
    }

    /// <summary>
    /// Unit test to verify that opening a listed file that is gone refuses it and takes it off the list.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_FileGone_IsForgotten()
    {
        // Arrange (Given)
        await this.OpenAsync(1);
        await this.OpenAsync(2);
        this._workspace!.Close(this._workspace.Tabs[0].Id);
        this._fileSystem!.RemoveFile(Note(1).Value);

        // Act (When)
        OpenOutcome outcome = await this._workspace.OpenAsync(Note(1), TabMode.Source);

        // Assert (Then)
        Assert.AreEqual(
            OpenStatus.NotFound,
            outcome.Status,
            "The gone file should be refused.");
        CollectionAssert.AreEqual(
            new[] { Note(2) },
            this._recent!.Files.ToArray(),
            "Only the file that still exists should be listed.");
    }

    /// <summary>
    /// Unit test to verify that saving a tab to a new file puts that file at the front.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsAsync_NewFile_GoesFirst()
    {
        // Arrange (Given)
        await this.OpenAsync(1);
        TabSnapshot untitled = this._workspace!.CreateUntitled(TabMode.Source);
        DocumentPath target = new DocumentPath(Notes + "harvest.md");

        // Act (When)
        await this._workspace.SaveAsAsync(untitled.Id, target);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { target, Note(1) },
            this._recent!.Files.ToArray(),
            "The saved file should be first.");
    }

    /// <summary>
    /// Unit test to verify that the list is written to the app state and read back by the next run.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task LoadAsync_NextRun_ReadsTheList()
    {
        // Arrange (Given)
        await this.OpenAsync(3);
        await this.OpenAsync(4);
        await this._workspace!.FlushAsync();
        using (ServiceProvider next = WorkspaceTestHost.CreateProvider(
            this._fileSystem!,
            new FakeTimeProvider(),
            new FakeDocumentWatcher()))
        {
            IRecentFiles recent = next.GetRequiredService<IRecentFiles>();

            // Act (When)
            await recent.LoadAsync();

            // Assert (Then)
            CollectionAssert.AreEqual(
                new[] { Note(4), Note(3) },
                recent.Files.ToArray(),
                "The next run should list the same files in the same order.");
        }
    }

    /// <summary>
    /// Unit test to verify that a file opened before the kept list is read stays at the front, as when a file named
    /// on the command line opens while the list loads.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task LoadAsync_AfterOpen_KeepsTheOpenedFileFirst()
    {
        // Arrange (Given)
        IAppStateStore store = this._provider!.GetRequiredService<IAppStateStore>();
        await store.UpdateAsync(state => state.WithRecentFiles([new RecentFile(Note(5).Value)]));
        await this.OpenAsync(6);

        // Act (When)
        await this._recent!.LoadAsync();

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Note(6), Note(5) },
            this._recent.Files.ToArray(),
            "The opened file should stay ahead of the kept list.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets one of the invented notes.
    /// </summary>
    /// <param name="index">The note's number, from 1 to 12.</param>
    /// <returns>Its path.</returns>
    private static DocumentPath Note(int index)
    {
        return new DocumentPath(Notes + $"bed-{index}.md");
    }

    /// <summary>
    /// Opens one of the invented notes.
    /// </summary>
    /// <param name="index">The note's number.</param>
    /// <returns>A task that completes when it is open.</returns>
    private async Task OpenAsync(int index)
    {
        OpenOutcome outcome = await this._workspace!.OpenAsync(Note(index), TabMode.Source);
        Assert.IsNotNull(
            outcome.Tab,
            $"bed-{index}.md should open.");
    }

    #endregion Private Methods
}
