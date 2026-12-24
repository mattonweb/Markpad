namespace Markpad.Test.Unit.Orchestrator.Workspace.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="Workspace"/> changes the encoding and line endings a tab's next
/// save writes (PRD EDIT-10).
/// </summary>
[TestClass]
public sealed class WorkspaceFormatTests
{
    /// <summary>
    /// The bytes of the invented note each test starts with: UTF-8 with no byte-order mark, and CRLF line endings.
    /// </summary>
    private static readonly byte[] NoteBytes = Encoding.ASCII.GetBytes("Beans\r\nPeas\r\n");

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
        this._fileSystem.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(NoteBytes));
        this._clock = new FakeTimeProvider();
        this._provider = WorkspaceTestHost.CreateProvider(this._fileSystem, this._clock, new FakeDocumentWatcher());
        this._workspace = this._provider.GetRequiredService<IWorkspace>();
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
    /// Unit test to verify that choosing another encoding marks the tab modified, and saving writes the file in it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ChangeFormat_Utf8WithBom_ModifiedUntilSavedWithMark()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();

        // Act (When)
        TabSnapshot changed = this.Change(tab.Id, Choice(CodePage.Utf8, byteOrderMark: true));
        TabSaveOutcome saved = await this._workspace!.SaveAsync(tab.Id);

        // Assert (Then)
        Assert.IsTrue(
            changed.Modified,
            "A new encoding should mark the tab modified, though its text is the same.");
        Assert.AreEqual(
            TabSaveStatus.Saved,
            saved.Status,
            "The save should succeed.");
        Assert.IsFalse(
            saved.Tab!.Modified,
            "The tab should not be modified once saved.");
        CollectionAssert.AreEqual(
            new byte[] { 0xEF, 0xBB, 0xBF }.Concat(NoteBytes).ToArray(),
            this.NoteOnDisk(),
            "The file should start with UTF-8's byte-order mark, its text and line endings unchanged.");
    }

    /// <summary>
    /// Unit test to verify that choosing the file's own encoding again leaves the tab unmodified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ChangeFormat_BackToOwnEncoding_NotModified()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.ChangeFormat(tab.Id, Choice(CodePage.Utf16LittleEndian, byteOrderMark: true));

        // Act (When)
        TabSnapshot back = this.Change(tab.Id, Choice(CodePage.Utf8, byteOrderMark: false));

        // Assert (Then)
        Assert.IsFalse(
            back.Modified,
            "The file's own encoding again should leave nothing to save.");
    }

    /// <summary>
    /// Unit test to verify that choosing LF ends every line with LF, a line added after it too, once saved.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ChangeFormat_LineFeed_SaveEndsEveryLineSo()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        FormatChoice lineFeed = Choice(CodePage.Utf8, byteOrderMark: false, LineEnding.LineFeed);

        // Act (When)
        TabSnapshot changed = this.Change(tab.Id, lineFeed);
        this._workspace!.Edit(tab.Id, changed.Version, Insert("Kale\n"));
        await this._workspace.SaveAsync(tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            tab.Version,
            changed.Version,
            "The text is the same, so its version should be too, and the page's next edit still applies.");
        Assert.AreEqual(
            "Kale\nBeans\nPeas\n",
            Encoding.UTF8.GetString(this.NoteOnDisk()),
            "Every line should end with LF, the line added after the change too.");
    }

    /// <summary>
    /// Unit test to verify that a text with no line breaks takes the ending for its first, which its file does not hold yet.
    /// </summary>
    [TestMethod]
    public void ChangeFormat_NoLineBreaks_ChangesNext()
    {
        // Arrange (Given)
        TabSnapshot tab = this._workspace!.CreateUntitled(TabMode.PlainText);
        this._workspace.Edit(tab.Id, tab.Version, Insert("Kale"));
        FormatChoice lineFeed = Choice(CodePage.Utf8, byteOrderMark: false, LineEnding.LineFeed);

        // Act (When)
        TabSnapshot changed = this.Change(tab.Id, lineFeed);

        // Assert (Then)
        Assert.AreEqual(
            new LineEndings([], LineEnding.LineFeed),
            changed.Format!.LineEndings,
            "The text should still have no line breaks, and its first should be LF.");
    }

    /// <summary>
    /// Unit test to verify that a save in an encoding that cannot hold the text is refused and writes nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ChangeFormat_CodePageWithoutCharacter_SaveRefused()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.Edit(tab.Id, tab.Version, Insert("Tea \u2615\n"));
        this._workspace.ChangeFormat(tab.Id, Choice(new CodePage(1252), byteOrderMark: false));

        // Act (When)
        TabSaveOutcome saved = await this._workspace.SaveAsync(tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            TabSaveStatus.Unencodable,
            saved.Status,
            "Windows-1252 has no cup of tea, so the save should be refused.");
        CollectionAssert.AreEqual(
            NoteBytes,
            this.NoteOnDisk(),
            "The file should be as it was.");
    }

    /// <summary>
    /// Unit test to verify that an encoding chosen and not saved comes back after a restart, still to be saved.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ChangeFormat_Restart_KeepsUnsavedEncoding()
    {
        // Arrange (Given)
        TabSnapshot tab = await this.OpenNoteAsync();
        this._workspace!.ChangeFormat(tab.Id, Choice(CodePage.Utf8, byteOrderMark: true));
        this._workspace.Arrange([tab.Id], tab.Id);
        await this._workspace.FlushAsync();
        this._restarted = WorkspaceTestHost.CreateProvider(this._fileSystem!, this._clock!, new FakeDocumentWatcher());
        IWorkspace restarted = this._restarted.GetRequiredService<IWorkspace>();

        // Act (When)
        await restarted.RestoreAsync();
        TabSnapshot restored = await restarted.LoadAsync(tab.Id) ?? throw new AssertFailedException("No tab came back.");

        // Assert (Then)
        Assert.IsTrue(
            restored.Format!.ByteOrderMark,
            "The chosen encoding should come back.");
        Assert.IsTrue(
            restored.Modified,
            "It is still not saved, so the tab should be modified.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes a choice of encoding that keeps each line's ending.
    /// </summary>
    /// <param name="encoding">The encoding.</param>
    /// <param name="byteOrderMark">Whether a save writes a byte-order mark.</param>
    /// <param name="ending">The ending every line takes, or <see langword="null"/> to keep each line's own.</param>
    /// <returns>The choice.</returns>
    private static FormatChoice Choice(CodePage encoding, bool byteOrderMark, LineEnding? ending = null)
    {
        return new FormatChoice { Encoding = encoding, ByteOrderMark = byteOrderMark, LineEnding = ending };
    }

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
    /// Changes a tab's format, which must find the tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="choice">The format.</param>
    /// <returns>The tab after the change.</returns>
    private TabSnapshot Change(TabId tab, FormatChoice choice)
    {
        return this._workspace!.ChangeFormat(tab, choice) ?? throw new AssertFailedException("The tab was not found.");
    }

    /// <summary>
    /// Opens the invented note.
    /// </summary>
    /// <returns>Its tab.</returns>
    private async Task<TabSnapshot> OpenNoteAsync()
    {
        return (await this._workspace!.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source)).Tab!;
    }

    /// <summary>
    /// Reads the invented note's bytes as they are on disk.
    /// </summary>
    /// <returns>The bytes.</returns>
    private byte[] NoteOnDisk()
    {
        return this._fileSystem!.File.ReadAllBytes(DocumentsAdapterTestHost.Note.Value);
    }

    #endregion Private Methods
}
