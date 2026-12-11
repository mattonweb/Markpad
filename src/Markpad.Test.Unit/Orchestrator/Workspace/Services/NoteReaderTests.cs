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
/// Contains unit tests for verifying how <see cref="NoteReader"/> reads the note a link leads to, for its preview:
/// from its tab when one holds it, and otherwise from an invented garden note on a fake disk.
/// </summary>
[TestClass]
public sealed class NoteReaderTests
{
    /// <summary>
    /// A second invented note, which no tab holds.
    /// </summary>
    private static readonly DocumentPath Seeds = new DocumentPath(@"C:\garden\notes\seeds.md");

    /// <summary>
    /// The fake disk.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The services under test.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// Creates the disk with the two notes, and the services.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._fileSystem.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData("# Plan\n\nBeans\n"));
        this._fileSystem.AddFile(Seeds.Value, new MockFileData("# Seeds\n\nRunner beans\n"));
        FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        this._provider = WorkspaceTestHost.CreateProvider(this._fileSystem, clock, new FakeDocumentWatcher());
    }

    /// <summary>
    /// Disposes of the services.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a note no tab holds is read from disk.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_NoteNotOpen_ReadsTheFile()
    {
        // Arrange (Given)
        INoteReader reader = this._provider!.GetRequiredService<INoteReader>();

        // Act (When)
        SessionText? text = await reader.ReadAsync(Seeds);

        // Assert (Then)
        Assert.AreEqual(
            "# Seeds\n\nRunner beans\n",
            text?.Value,
            "The file's text should be read.");
    }

    /// <summary>
    /// Unit test to verify that a note a tab holds is read from the tab, unsaved changes and all, whatever case its
    /// path is written in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_NoteOpenWithChanges_ReadsTheTab()
    {
        // Arrange (Given)
        IWorkspace workspace = this._provider!.GetRequiredService<IWorkspace>();
        OpenOutcome opened = await workspace.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.LivePreview);
        TabSnapshot tab = opened.Tab!;
        TextChange change = new TextChange
        {
            From = new TextPosition(0),
            To = new TextPosition(0),
            Inserted = new SessionText("Broad "),
        };
        workspace.Edit(tab.Id, tab.Version, new ChangeSet { Changes = [change] });
        INoteReader reader = this._provider!.GetRequiredService<INoteReader>();

        // Act (When)
        SessionText? text = await reader.ReadAsync(new DocumentPath(@"C:\GARDEN\notes\Plan.md"));

        // Assert (Then)
        Assert.AreEqual(
            "Broad # Plan\n\nBeans\n",
            text?.Value,
            "The tab's unsaved text should be read, not the file's.");
    }

    /// <summary>
    /// Unit test to verify that a note that is missing, or longer than a preview shows, gives no text.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_MissingOrTooLong_GivesNone()
    {
        // Arrange (Given)
        DocumentPath longNote = new DocumentPath(@"C:\garden\notes\long.md");
        this._fileSystem!.AddFile(longNote.Value, new MockFileData(new string('b', NoteReader.MostCharacters + 1)));
        INoteReader reader = this._provider!.GetRequiredService<INoteReader>();

        // Act (When)
        SessionText? missing = await reader.ReadAsync(new DocumentPath(@"C:\garden\notes\none.md"));
        SessionText? tooLong = await reader.ReadAsync(longNote);

        // Assert (Then)
        Assert.IsNull(missing, "A missing note should give no text.");
        Assert.IsNull(tooLong, "A note longer than a preview shows should give no text.");
    }

    #endregion Public Methods
}
