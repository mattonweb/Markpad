namespace Markpad.Test.Unit.Orchestrator.Workspace.Services;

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
/// Contains unit tests for verifying the encoding and line endings <see cref="Workspace"/> saves a new file with
/// (PRD EDIT-17).
/// </summary>
[TestClass]
public sealed class WorkspaceNewFileTests
{
    /// <summary>
    /// The format the tests give new files, unlike the usual one in every part.
    /// </summary>
    private static readonly FormatChoice Utf16LineFeed = new FormatChoice
    {
        Encoding = CodePage.Utf16LittleEndian,
        ByteOrderMark = true,
        LineEnding = LineEnding.LineFeed,
    };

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
    /// Builds the workspace over a fake file system holding an invented note with LF line endings before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._fileSystem.AddFile(
            DocumentsAdapterTestHost.Note.Value,
            new MockFileData(Encoding.ASCII.GetBytes("Beans\nPeas\n")));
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
    /// Unit test to verify that a new tab with a format is not modified while empty, and saves its text in the format.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CreateUntitled_Format_SavesInIt()
    {
        // Arrange (Given)
        TabSnapshot tab = this._workspace!.CreateUntitled(TabMode.PlainText, Utf16LineFeed);

        // Act (When)
        this._workspace.Edit(tab.Id, tab.Version, Replace(0, "Kale\nLeeks\n"));
        await this._workspace.SaveAsAsync(tab.Id, DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.IsFalse(tab.Modified, "An empty new tab should have nothing to save, whatever its format.");
        CollectionAssert.AreEqual(
            new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes("Kale\nLeeks\n")).ToArray(),
            this.NoteOnDisk(),
            "The file should be UTF-16 with its mark, and each line should end with LF.");
    }

    /// <summary>
    /// Unit test to verify that a new tab with no format given saves as UTF-8 with CRLF.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CreateUntitled_NoFormat_SavesUtf8WithCrlf()
    {
        // Arrange (Given)
        TabSnapshot tab = this._workspace!.CreateUntitled(TabMode.PlainText);

        // Act (When)
        this._workspace.Edit(tab.Id, tab.Version, Replace(0, "Kale\n"));
        await this._workspace.SaveAsAsync(tab.Id, DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            "Kale\r\n",
            Encoding.ASCII.GetString(this.NoteOnDisk()),
            "The file should be UTF-8 with no mark, and its line should end with CRLF.");
    }

    /// <summary>
    /// Unit test to verify that a new tab keeps its format across a restart, both empty and with text that has no line
    /// break to show its ending.
    /// </summary>
    /// <param name="text">The tab's text.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("")]
    [DataRow("Kale")]
    public async Task CreateUntitled_Restart_KeepsFormat(string text)
    {
        // Arrange (Given)
        TabSnapshot tab = this._workspace!.CreateUntitled(TabMode.PlainText, Utf16LineFeed);
        this._workspace.Edit(tab.Id, tab.Version, Replace(0, text));
        await this._workspace.FlushAsync();
        this._restarted = WorkspaceTestHost.CreateProvider(this._fileSystem!, this._clock!, new FakeDocumentWatcher());
        IWorkspace restarted = this._restarted.GetRequiredService<IWorkspace>();

        // Act (When)
        await restarted.RestoreAsync();
        TabSnapshot restored = await restarted.LoadAsync(tab.Id) ?? throw new AssertFailedException("No tab came back.");

        // Assert (Then)
        Assert.AreEqual(text, restored.Text!.Value.Value, "The text should come back.");
        Assert.AreEqual(text.Length > 0, restored.Modified, "Only a tab with text should be modified.");
        Assert.AreEqual(CodePage.Utf16LittleEndian, restored.Format!.Encoding, "The encoding should come back.");
        Assert.IsTrue(restored.Format.ByteOrderMark, "The byte-order mark should come back.");
        Assert.AreEqual(LineEnding.LineFeed, restored.Format.LineEndings.Next, "The line ending should come back.");
    }

    /// <summary>
    /// Unit test to verify that a file with LF line endings keeps them when all its text is deleted and typed anew.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Edit_LineFeedFileClearedThenTyped_KeepsLineFeed()
    {
        // Arrange (Given)
        TabSnapshot tab = (await this._workspace!.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.Source)).Tab!;

        // Act (When)
        TabSnapshot cleared = this._workspace.Edit(tab.Id, tab.Version, Replace(11, string.Empty)).Tab!;
        this._workspace.Edit(tab.Id, cleared.Version, Replace(0, "Kale\n"));
        await this._workspace.SaveAsync(tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            "Kale\n",
            Encoding.ASCII.GetString(this.NoteOnDisk()),
            "The new line should end as the file's lines did.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a change set that replaces the start of the text.
    /// </summary>
    /// <param name="length">How many characters are replaced.</param>
    /// <param name="inserted">The text that replaces them.</param>
    /// <returns>The change set.</returns>
    private static ChangeSet Replace(int length, string inserted)
    {
        TextChange change = new TextChange
        {
            From = new TextPosition(0),
            To = new TextPosition(length),
            Inserted = new SessionText(inserted),
        };
        return new ChangeSet { Changes = [change] };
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
