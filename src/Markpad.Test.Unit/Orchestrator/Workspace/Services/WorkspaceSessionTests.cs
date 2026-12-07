namespace Markpad.Test.Unit.Orchestrator.Workspace.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="Workspace"/> keeps tabs in the session store and restores them
/// (PRD SESS-1 to SESS-8, docs/SDD.md section 5.6).
/// </summary>
[TestClass]
public sealed class WorkspaceSessionTests
{
    /// <summary>
    /// The folder that holds each tab's unsaved text.
    /// </summary>
    private static readonly string TextFolder = DocumentsAdapterTestHost.Options.SessionFolder.Value + @"\tabs";

    /// <summary>
    /// The fake file system, shared by the workspace before and after a restart.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The fake clock.
    /// </summary>
    private FakeTimeProvider? _clock;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The services after a simulated restart, when a test makes one.
    /// </summary>
    private ServiceProvider? _restarted;

    /// <summary>
    /// Builds the workspace over a fake file system holding the invented note before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._fileSystem.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData("Beans\r\nPeas\r\n"));
        this._clock = new FakeTimeProvider();
        this._provider = WorkspaceTestHost.CreateProvider(this._fileSystem, this._clock, new FakeDocumentWatcher());
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
        this._restarted?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a modified tab's text reaches the store within two seconds of the change, and saving
    /// the tab deletes it (PRD SESS-2).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Edit_AfterDelay_TextIsStoredUntilSaved()
    {
        // Arrange (Given)
        IWorkspace workspace = this._provider!.GetRequiredService<IWorkspace>();
        TabSnapshot tab = (await workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.LivePreview)).Tab!;
        workspace.Edit(tab.Id, tab.Version, Insert("Broad "));
        string textFile = TextFolder + @"\" + tab.Id + ".json";

        // Act (When)
        this._clock!.Advance(TimeSpan.FromSeconds(2));
        bool storedAfterDelay = this._fileSystem!.File.Exists(textFile);
        await workspace.SaveAsync(tab.Id);
        this._clock.Advance(TimeSpan.FromSeconds(2));

        // Assert (Then)
        Assert.IsTrue(
            storedAfterDelay,
            "The unsaved text should be stored within two seconds.");
        Assert.IsFalse(
            this._fileSystem.File.Exists(textFile),
            "Saving should delete the stored text.");
    }

    /// <summary>
    /// Unit test to verify that after a quit, every tab comes back in order with the selected one loaded, unsaved
    /// text included, and the others loaded only when selected (PRD SESS-1, SESS-6).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RestoreAsync_AfterFlush_RestoresTabsAndUnsavedText()
    {
        // Arrange (Given)
        IWorkspace workspace = this._provider!.GetRequiredService<IWorkspace>();
        TabSnapshot note = (await workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source)).Tab!;
        TabSnapshot untitled = workspace.CreateUntitled(TabMode.PlainText);
        workspace.Edit(untitled.Id, untitled.Version, Insert("Water the seedlings"));
        workspace.Arrange([note.Id, untitled.Id], untitled.Id);
        await workspace.FlushAsync();
        IWorkspace restarted = this.Restart();

        // Act (When)
        TabId? selected = await restarted.RestoreAsync();
        bool readBeforeSelected = restarted.Tabs[0].Text is not null;
        TabSnapshot? other = await restarted.LoadAsync(note.Id);

        // Assert (Then)
        Assert.AreEqual(
            untitled.Id,
            selected,
            "The selected tab should be restored as selected.");
        Assert.HasCount(
            2,
            restarted.Tabs,
            "Both tabs should come back.");
        Assert.IsFalse(
            readBeforeSelected,
            "The unselected tab should not be read until it is selected.");
        Assert.AreEqual(
            "Water the seedlings",
            restarted.Tabs[1].Text!.Value.Value,
            "The untitled tab's unsaved text should come back.");
        Assert.AreEqual(
            "Beans\nPeas\n",
            other!.Text!.Value.Value,
            "The other tab should load when selected.");
    }

    /// <summary>
    /// Unit test to verify that a restored tab not yet loaded counts as modified when it had unsaved text, and not
    /// when it had none, so its dot shows and closing it asks first (PRD SESS-4, SESS-6).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RestoreAsync_UnsavedTabNotSelected_IsModifiedBeforeLoading()
    {
        // Arrange (Given)
        IWorkspace workspace = this._provider!.GetRequiredService<IWorkspace>();
        TabSnapshot note = (await workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source)).Tab!;
        TabSnapshot untitled = workspace.CreateUntitled(TabMode.PlainText);
        workspace.Edit(untitled.Id, untitled.Version, Insert("Water the seedlings"));
        TabSnapshot empty = workspace.CreateUntitled(TabMode.PlainText);
        workspace.Arrange([untitled.Id, empty.Id, note.Id], note.Id);
        await workspace.FlushAsync();
        IWorkspace restarted = this.Restart();

        // Act (When)
        await restarted.RestoreAsync();

        // Assert (Then)
        TabSnapshot kept = restarted.Tabs[0];
        Assert.IsNull(
            kept.Text,
            "The tab with unsaved text should not be loaded until it is selected.");
        Assert.IsTrue(
            kept.Modified,
            "The tab with unsaved text should count as modified before it loads.");
        Assert.IsFalse(
            restarted.Tabs[1].Modified,
            "An empty untitled tab should not count as modified.");
        Assert.IsFalse(
            restarted.Tabs[2].Modified,
            "The file's tab should not count as modified.");
    }

    /// <summary>
    /// Unit test to verify that a restored tab with unsaved text whose file changed while Markpad was closed shows
    /// the bar (PRD SESS-5).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RestoreAsync_FileChangedWhileClosed_ShowsBar()
    {
        // Arrange (Given)
        IWorkspace workspace = this._provider!.GetRequiredService<IWorkspace>();
        TabSnapshot note = (await workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source)).Tab!;
        workspace.Edit(note.Id, note.Version, Insert("Broad "));
        workspace.Arrange([note.Id], note.Id);
        await workspace.FlushAsync();
        await this._fileSystem!.File.WriteAllTextAsync(DocumentsAdapterTestHost.Note.Value, "Kale\r\n");
        IWorkspace restarted = this.Restart();

        // Act (When)
        await restarted.RestoreAsync();

        // Assert (Then)
        TabSnapshot restored = restarted.Tabs[0];
        Assert.AreEqual(
            DiskState.ChangedOnDisk,
            restored.Disk,
            "The bar should show.");
        Assert.AreEqual(
            "Broad Beans\nPeas\n",
            restored.Text!.Value.Value,
            "The unsaved text should be kept.");
        Assert.IsTrue(
            restored.Modified,
            "The tab should be modified.");
    }

    /// <summary>
    /// Unit test to verify that with session restore turned off nothing is written (PRD SESS-8).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FlushAsync_RestoreSessionOff_WritesNothing()
    {
        // Arrange (Given)
        using (ServiceProvider provider = WorkspaceTestHost.CreateProvider(
            this._fileSystem!,
            this._clock!,
            new FakeDocumentWatcher(),
            restoreSession: false))
        {
            IWorkspace workspace = provider.GetRequiredService<IWorkspace>();
            TabSnapshot untitled = workspace.CreateUntitled(TabMode.Source);
            workspace.Edit(untitled.Id, untitled.Version, Insert("Water"));

            // Act (When)
            this._clock!.Advance(TimeSpan.FromSeconds(2));
            await workspace.FlushAsync();
        }

        // Assert (Then)
        Assert.IsFalse(
            this._fileSystem!.Directory.Exists(DocumentsAdapterTestHost.Options.SessionFolder.Value),
            "Nothing should be written.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a change set that inserts text at the start.
    /// </summary>
    /// <param name="inserted">The text.</param>
    /// <returns>The change set.</returns>
    private static ChangeSet Insert(string inserted)
    {
        TextChange change = new TextChange
        {
            From = new TextPosition(0),
            To = new TextPosition(0),
            Inserted = new SessionText(inserted),
        };
        return new ChangeSet { Changes = [change] };
    }

    /// <summary>
    /// Simulates quitting and starting again: a new workspace over the same files.
    /// </summary>
    /// <returns>The new workspace.</returns>
    private IWorkspace Restart()
    {
        this._restarted = WorkspaceTestHost.CreateProvider(this._fileSystem!, this._clock!, new FakeDocumentWatcher());
        return this._restarted.GetRequiredService<IWorkspace>();
    }

    #endregion Private Methods
}
