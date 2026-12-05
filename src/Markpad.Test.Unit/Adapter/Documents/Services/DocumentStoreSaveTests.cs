namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DocumentStore"/> saves files: reading then saving gives back the
/// original bytes, and a save that cannot complete leaves the file as it was (PRD SAVE-1, SAVE-2, goal 5).
/// </summary>
[TestClass]
public sealed class DocumentStoreSaveTests
{
    /// <summary>
    /// The fake file system the tests write their invented files to.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The store under test.
    /// </summary>
    private IDocumentStore? _store;

    /// <summary>
    /// Registers the adapter over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = DocumentsAdapterTestHost.CreateProvider(this._fileSystem);
        this._store = this._provider.GetRequiredService<IDocumentStore>();
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that reading a file and saving it unedited writes exactly the bytes it was read from,
    /// whatever its encoding, byte-order mark, line endings, final newline and spacing.
    /// </summary>
    /// <param name="hex">The file's bytes, as hexadecimal.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("4265616E730A57617465720A")]
    [DataRow("4265616E730D0A57617465720D0A")]
    [DataRow("4265616E730D57617465720D")]
    [DataRow("4265616E730D0A57617465720A536F770D4865726273")]
    [DataRow("4265616E7320200D0A0D0A0D0A")]
    [DataRow("EFBBBF4265616E730D0A")]
    [DataRow("EFBBBFC2A04265616E73C2A00A")]
    [DataRow("FFFE420065006100E9000D000A00")]
    [DataRow("FEFF00420065006100E9000D000A")]
    [DataRow("43616665E90D0A9620446F6E65")]
    [DataRow("")]
    [DataRow("0D0D0A0A")]
    public async Task SaveAsync_UneditedDocument_WritesOriginalBytes(string hex)
    {
        // Arrange (Given)
        byte[] original = Convert.FromHexString(hex);
        this._fileSystem!.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(original));
        ReadOutcome read = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Act (When)
        SaveOutcome saved = await this._store.SaveAsync(
            DocumentsAdapterTestHost.Note,
            read.Document!.Text,
            read.Document.Format);

        // Assert (Then)
        Assert.AreEqual(
            SaveStatus.Saved,
            saved.Status,
            "The save should succeed.");
        CollectionAssert.AreEqual(
            original,
            await this._fileSystem.File.ReadAllBytesAsync(DocumentsAdapterTestHost.Note.Value),
            "Read then save should give the original bytes.");
        Assert.AreEqual(
            read.Document.Hash,
            saved.Hash,
            "The saved bytes should hash the same as the bytes read.");
    }

    /// <summary>
    /// Unit test to verify that a save leaves no temporary file behind.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_Success_LeavesNoTemporaryFile()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData("Beans\n"));
        TextFormat format = await this.ReadFormatAsync();

        // Act (When)
        await this._store!.SaveAsync(DocumentsAdapterTestHost.Note, new SessionText("Peas\n"), format);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { DocumentsAdapterTestHost.Note.Value },
            this._fileSystem.Directory.GetFiles(@"C:\garden\notes"),
            "Only the note should remain.");
        Assert.AreEqual(
            "Peas\n",
            await this._fileSystem.File.ReadAllTextAsync(DocumentsAdapterTestHost.Note.Value),
            "The note should hold the new text.");
    }

    /// <summary>
    /// Unit test to verify that text the file's encoding cannot represent is refused, and the file is untouched.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_CharacterOutsideCodePage_IsUnencodableAndFileUntouched()
    {
        // Arrange (Given)
        byte[] original = [0x43, 0x61, 0x66, 0xE9, 0x0A];
        this._fileSystem!.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(original));
        TextFormat format = await this.ReadFormatAsync();

        // Act (When)
        SaveOutcome saved = await this._store!.SaveAsync(
            DocumentsAdapterTestHost.Note,
            new SessionText("Café → garden\n"),
            format);

        // Assert (Then)
        Assert.AreEqual(
            SaveStatus.Unencodable,
            saved.Status,
            "An arrow is not in Windows-1252, so saving would lose it.");
        CollectionAssert.AreEqual(
            original,
            await this._fileSystem.File.ReadAllBytesAsync(DocumentsAdapterTestHost.Note.Value),
            "The file should be untouched.");
    }

    /// <summary>
    /// Unit test to verify that saving a file that does not exist yet, as Save As does, creates it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_NewFile_IsCreated()
    {
        // Arrange (Given)
        this._fileSystem!.Directory.CreateDirectory(@"C:\garden\notes");
        LineEndingRun windows = new LineEndingRun
        {
            Ending = LineEnding.CarriageReturnLineFeed,
            Count = new LineCount(2),
        };
        TextFormat format = new TextFormat
        {
            Encoding = CodePage.Utf8,
            ByteOrderMark = false,
            LineEndings = new LineEndings([windows]),
        };

        // Act (When)
        SaveOutcome saved = await this._store!.SaveAsync(
            DocumentsAdapterTestHost.Note,
            new SessionText("Beans\nPeas\n"),
            format);

        // Assert (Then)
        Assert.AreEqual(
            SaveStatus.Saved,
            saved.Status,
            "The new file should be saved.");
        Assert.AreEqual(
            "Beans\r\nPeas\r\n",
            await this._fileSystem.File.ReadAllTextAsync(DocumentsAdapterTestHost.Note.Value),
            "The new file should use the format's line endings.");
    }

    /// <summary>
    /// Unit test to verify that saving a file reached through a directory link writes the real file and leaves the
    /// link in place (PRD OPEN-13).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_ThroughDirectoryLink_WritesRealFileAndKeepsLink()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(@"C:\shared\skills\SKILL.md", new MockFileData("# Shared\n"));
        this._fileSystem.Directory.CreateDirectory(@"C:\garden");
        this._fileSystem.Directory.CreateSymbolicLink(@"C:\garden\skills", @"C:\shared\skills");
        DocumentPath opened = new DocumentPath(@"C:\garden\skills\SKILL.md");
        ReadOutcome read = await this._store!.ReadAsync(opened);

        // Act (When)
        SaveOutcome saved = await this._store.SaveAsync(opened, new SessionText("# Edited\n"), read.Document!.Format);

        // Assert (Then)
        Assert.AreEqual(
            new DocumentPath(@"C:\shared\skills\SKILL.md"),
            saved.RealPath,
            "The real file should be written.");
        Assert.AreEqual(
            "# Edited\n",
            await this._fileSystem.File.ReadAllTextAsync(@"C:\shared\skills\SKILL.md"),
            "The real file should hold the new text.");
        Assert.IsNotNull(
            this._fileSystem.DirectoryInfo.New(@"C:\garden\skills").LinkTarget,
            "The link should still be a link.");
    }

    /// <summary>
    /// Unit test to verify that an edited line takes the file's encoding and the endings of untouched lines stay.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_EditedMixedFile_ChangesOnlyEditedLine()
    {
        // Arrange (Given)
        byte[] original = Convert.FromHexString("4265616E730D0A50656173" + "0A" + "536F770D0A");
        this._fileSystem!.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(original));
        ReadOutcome read = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);
        string edited = read.Document!.Text.Value.Replace("Peas", "Green peas", StringComparison.Ordinal);

        // Act (When)
        await this._store.SaveAsync(DocumentsAdapterTestHost.Note, new SessionText(edited), read.Document.Format);

        // Assert (Then)
        Assert.AreEqual(
            "Beans\r\nGreen peas\nSow\r\n",
            await this._fileSystem.File.ReadAllTextAsync(DocumentsAdapterTestHost.Note.Value),
            "The edited line should keep its LF, and the others their CRLF.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads the invented note and returns its format.
    /// </summary>
    /// <returns>The format.</returns>
    private async Task<TextFormat> ReadFormatAsync()
    {
        ReadOutcome read = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);
        return read.Document!.Format;
    }

    #endregion Private Methods
}
