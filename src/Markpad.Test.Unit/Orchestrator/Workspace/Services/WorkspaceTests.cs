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
/// Contains unit tests for verifying how <see cref="Workspace"/> opens, edits and saves tabs, and decides what a
/// change on disk means (PRD SAVE-1 to SAVE-8, docs/SDD.md sections 5.3 and 5.5).
/// </summary>
[TestClass]
public sealed class WorkspaceTests
{
    /// <summary>
    /// The text of the invented note each test starts with.
    /// </summary>
    private const string NoteText = "Beans\r\nPeas\r\n";

    /// <summary>
    /// The fake file system.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The watcher the tests drive.
    /// </summary>
    private FakeDocumentWatcher? _watcher;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The workspace under test.
    /// </summary>
    private IWorkspace? _workspace;

    /// <summary>
    /// Builds the workspace over a fake file system holding the invented note before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._fileSystem.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(NoteText));
        this._watcher = new FakeDocumentWatcher();
        this._provider = WorkspaceTestHost.CreateProvider(this._fileSystem, new FakeTimeProvider(), this._watcher);
        this._workspace = this._provider.GetRequiredService<IWorkspace>();
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that opening a file gives an unmodified tab with its session text, and watches the file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TextFile_OpensUnmodifiedTab()
    {
        // Arrange (Given)
        DocumentPath note = DocumentsAdapterTestHost.Note;

        // Act (When)
        OpenOutcome outcome = await this._workspace!.OpenAsync(note, TabMode.LivePreview);

        // Assert (Then)
        Assert.AreEqual(
            OpenStatus.Opened,
            outcome.Status,
            "The note should open.");
        Assert.AreEqual(
            "Beans\nPeas\n",
            outcome.Tab!.Text!.Value.Value,
            "The tab should hold the session text, joined with \\n.");
        Assert.IsFalse(
            outcome.Tab.Modified,
            "A file just opened is not modified.");
        Assert.IsTrue(
            this._watcher!.IsWatching(note),
            "The file should be watched.");
    }

    /// <summary>
    /// Unit test to verify that opening a file that is already open returns its tab instead of a second one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_SameFileTwice_ReturnsExistingTab()
    {
        // Arrange (Given)
        OpenOutcome first = await this._workspace!.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.LivePreview);

        // Act (When)
        OpenOutcome second = await this._workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source);

        // Assert (Then)
        Assert.AreEqual(
            OpenStatus.AlreadyOpen,
            second.Status,
            "The second open should find the first tab.");
        Assert.AreEqual(
            first.Tab!.Id,
            second.Tab!.Id,
            "Both should be the same tab.");
        Assert.HasCount(
            1,
            this._workspace.Tabs,
            "There should be one tab.");
    }

    /// <summary>
    /// Unit test to verify that a file over 10 MB is refused with its size and opens no tab (PRD OPEN-10).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TooLarge_IsRefused()
    {
        // Arrange (Given)
        DocumentPath large = new DocumentPath(@"C:\garden\notes\seed-catalog.md");
        this._fileSystem!.AddFile(large.Value, new MockFileData(new byte[FileSize.Limit.Bytes + 1]));

        // Act (When)
        OpenOutcome outcome = await this._workspace!.OpenAsync(large, TabMode.LivePreview);

        // Assert (Then)
        Assert.AreEqual(
            OpenStatus.TooLarge,
            outcome.Status,
            "The file should be refused for its size.");
        Assert.IsEmpty(
            this._workspace.Tabs,
            "No tab should open.");
    }

    /// <summary>
    /// Unit test to verify that an edit against the current version applies and marks the tab modified, and undoing
    /// it clears the mark because the texts match again (PRD SAVE-3).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Edit_ThenUndo_ModifiedFollowsText()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();

        // Act (When)
        EditOutcome typed = this._workspace!.Edit(tab.Id, tab.Version, Replace(0, 0, "Broad "));
        EditOutcome undone = this._workspace.Edit(tab.Id, typed.Tab!.Version, Replace(0, 6, string.Empty));

        // Assert (Then)
        Assert.AreEqual(
            EditStatus.Applied,
            typed.Status,
            "The edit should apply.");
        Assert.IsTrue(
            typed.Tab.Modified,
            "The edited tab should be modified.");
        Assert.IsFalse(
            undone.Tab!.Modified,
            "Undoing back to the saved text should clear the mark.");
    }

    /// <summary>
    /// Unit test to verify that an edit made against an old version asks the page to resynchronize and changes
    /// nothing (docs/SDD.md section 5.3).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Edit_StaleVersion_AsksForResync()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.Edit(tab.Id, tab.Version, Replace(0, 0, "Broad "));

        // Act (When)
        EditOutcome stale = this._workspace.Edit(tab.Id, tab.Version, Replace(0, 0, "Green "));

        // Assert (Then)
        Assert.AreEqual(
            EditStatus.Resync,
            stale.Status,
            "A change against an old version should be refused.");
        Assert.AreEqual(
            "Broad Beans\nPeas\n",
            stale.Tab!.Text!.Value.Value,
            "The text should be as the first edit left it.");
    }

    /// <summary>
    /// Unit test to verify that saving writes the file with its own line endings, clears the modified mark, and the
    /// watcher's report of that save changes nothing (PRD SAVE-6).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_Modified_WritesFileAndOwnChangeIsSilent()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.Edit(tab.Id, tab.Version, Replace(0, 0, "Broad "));
        int notices = 0;
        this._workspace.Noticed += (_, _) => notices++;

        // Act (When)
        TabSaveOutcome saved = await this._workspace.SaveAsync(tab.Id);
        await this.RaiseChangedAsync();

        // Assert (Then)
        Assert.AreEqual(
            TabSaveStatus.Saved,
            saved.Status,
            "The save should succeed.");
        Assert.AreEqual(
            "Broad Beans\r\nPeas\r\n",
            await this._fileSystem!.File.ReadAllTextAsync(DocumentsAdapterTestHost.Note.Value),
            "The file should keep its CRLF endings.");
        Assert.IsFalse(
            saved.Tab!.Modified,
            "A saved tab is not modified.");
        Assert.AreEqual(
            0,
            notices,
            "Markpad's own save should raise no notice.");
    }

    /// <summary>
    /// Unit test to verify that an untitled tab needs a path to save, and Save As gives it one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_Untitled_NeedsPathThenSaveAsWrites()
    {
        // Arrange (Given)
        TabSnapshot tab = this._workspace!.CreateUntitled(TabMode.Source);
        this._workspace.Edit(tab.Id, tab.Version, Replace(0, 0, "Sow\nWater"));
        DocumentPath target = new DocumentPath(@"C:\garden\notes\week.md");

        // Act (When)
        TabSaveOutcome first = await this._workspace.SaveAsync(tab.Id);
        TabSaveOutcome saved = await this._workspace.SaveAsAsync(tab.Id, target);

        // Assert (Then)
        Assert.AreEqual(
            TabSaveStatus.NeedsPath,
            first.Status,
            "An untitled tab has nowhere to save.");
        Assert.AreEqual(
            "Sow\r\nWater",
            await this._fileSystem!.File.ReadAllTextAsync(target.Value),
            "New lines in a new document take CRLF.");
        Assert.AreEqual(
            target,
            saved.Tab!.Path,
            "The tab should now show the file.");
        Assert.IsTrue(
            this._watcher!.IsWatching(target),
            "The new file should be watched.");
    }

    /// <summary>
    /// Unit test to verify that another program's change to an unmodified tab's file reloads it silently with the
    /// new text (PRD SAVE-5).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task DiskChange_Unmodified_ReloadsSilently()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        TabNoticeEventArgs? notice = null;
        this._workspace!.Noticed += (_, args) => notice = args;
        await this._fileSystem!.File.WriteAllTextAsync(DocumentsAdapterTestHost.Note.Value, "Kale\r\n");

        // Act (When)
        await this.RaiseChangedAsync();

        // Assert (Then)
        Assert.AreEqual(
            NoticeKind.Reloaded,
            notice?.Kind,
            "The tab should reload.");
        Assert.AreEqual(
            "Kale\n",
            notice!.Tab.Text!.Value.Value,
            "The tab should hold the new text.");
        Assert.IsTrue(
            notice.Tab.Version.Value > tab.Version.Value,
            "The reload should be a new version.");
    }

    /// <summary>
    /// Unit test to verify that another program's change to a modified tab's file shows the bar, Keep Mine clears
    /// it, and a later report of the same content does not show it again (PRD SAVE-5).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task DiskChange_Modified_ShowsBarUntilKeepMine()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.Edit(tab.Id, tab.Version, Replace(0, 0, "Broad "));
        await this._fileSystem!.File.WriteAllTextAsync(DocumentsAdapterTestHost.Note.Value, "Kale\r\n");
        await this.RaiseChangedAsync();
        DiskState shown = this._workspace.Tabs[0].Disk;

        // Act (When)
        TabSnapshot? kept = this._workspace.KeepMine(tab.Id);
        await this.RaiseChangedAsync();

        // Assert (Then)
        Assert.AreEqual(
            DiskState.ChangedOnDisk,
            shown,
            "The bar should show.");
        Assert.AreEqual(
            DiskState.Current,
            this._workspace.Tabs[0].Disk,
            "Keep Mine should clear the bar, and the same content should not show it again.");
        Assert.AreEqual(
            "Broad Beans\nPeas\n",
            kept!.Text!.Value.Value,
            "Keep Mine keeps the tab's text.");
    }

    /// <summary>
    /// Unit test to verify that Reload replaces a modified tab's text with the file's.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReloadAsync_ModifiedTab_TakesFileText()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.Edit(tab.Id, tab.Version, Replace(0, 0, "Broad "));
        await this._fileSystem!.File.WriteAllTextAsync(DocumentsAdapterTestHost.Note.Value, "Kale\r\n");

        // Act (When)
        TabSnapshot? reloaded = await this._workspace.ReloadAsync(tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            "Kale\n",
            reloaded!.Text!.Value.Value,
            "Reload should take the file's text.");
        Assert.IsFalse(
            reloaded.Modified,
            "A reloaded tab is not modified.");
    }

    /// <summary>
    /// Unit test to verify that a deleted file keeps the tab's text, marks it missing, and Save becomes Save As
    /// (PRD SAVE-8).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task DiskChange_Deleted_MarksMissingAndSaveNeedsPath()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._fileSystem!.File.Delete(DocumentsAdapterTestHost.Note.Value);

        // Act (When)
        DiskChange deleted = new DiskChange { Kind = DiskChangeKind.Deleted, Path = DocumentsAdapterTestHost.Note };
        await this._watcher!.RaiseAsync(deleted);
        TabSaveOutcome saved = await this._workspace!.SaveAsync(tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            DiskState.Missing,
            saved.Tab!.Disk,
            "The tab should be marked missing.");
        Assert.AreEqual(
            TabSaveStatus.NeedsPath,
            saved.Status,
            "Save should become Save As.");
        Assert.AreEqual(
            "Beans\nPeas\n",
            saved.Tab.Text!.Value.Value,
            "The tab should keep its text.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a change set of one replacement.
    /// </summary>
    /// <param name="from">Where the replaced range starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="inserted">The text put in its place.</param>
    /// <returns>The change set.</returns>
    private static ChangeSet Replace(int from, int to, string inserted)
    {
        TextChange change = new TextChange
        {
            From = new TextPosition(from),
            To = new TextPosition(to),
            Inserted = new SessionText(inserted),
        };
        return new ChangeSet { Changes = [change] };
    }

    /// <summary>
    /// Opens the invented note.
    /// </summary>
    /// <returns>Its tab.</returns>
    private async Task<TabSnapshot> OpenNoteAsync()
    {
        OpenOutcome outcome = await this._workspace!.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.LivePreview);
        return outcome.Tab!;
    }

    /// <summary>
    /// Reads the note as it is now and reports it as changed, as the real watcher would.
    /// </summary>
    /// <returns>A task that completes when the workspace has handled the change.</returns>
    private async Task RaiseChangedAsync()
    {
        IDocumentStore store = this._provider!.GetRequiredService<IDocumentStore>();
        ReadOutcome read = await store.ReadAsync(DocumentsAdapterTestHost.Note);
        await this._watcher!.RaiseAsync(new DiskChange
        {
            Kind = DiskChangeKind.Changed,
            Path = DocumentsAdapterTestHost.Note,
            Document = read.Document,
        });
    }

    #endregion Private Methods
}
