namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DocumentStore"/> reads files: the encoding it detects, the files it
/// refuses, and the session text it builds (PRD OPEN-8 to OPEN-12).
/// </summary>
[TestClass]
public sealed class DocumentStoreReadTests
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
    /// Unit test to verify that a byte-order mark decides the encoding.
    /// </summary>
    /// <param name="preamble">The byte-order mark, as hexadecimal.</param>
    /// <param name="codePage">The code page expected.</param>
    /// <param name="bigEndian">Whether the text after the mark is big-endian UTF-16.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("EFBBBF", 65001, false)]
    [DataRow("FFFE", 1200, false)]
    [DataRow("FEFF", 1201, true)]
    public async Task ReadAsync_ByteOrderMark_DecidesEncoding(string preamble, int codePage, bool bigEndian)
    {
        // Arrange (Given)
        Encoding body = codePage == 65001
            ? new UTF8Encoding(false)
            : new UnicodeEncoding(bigEndian, false);
        byte[] bytes = System.Convert.FromHexString(preamble).Concat(body.GetBytes("# Beans\n")).ToArray();
        this.WriteNote(bytes);

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.Loaded,
            outcome.Status,
            "The file should be read.");
        Assert.AreEqual(
            new CodePage(codePage),
            outcome.Document!.Format.Encoding,
            "The byte-order mark should decide the encoding.");
        Assert.IsTrue(
            outcome.Document.Format.ByteOrderMark,
            "The mark should be recorded, so saving writes it again.");
        Assert.AreEqual(
            "# Beans\n",
            outcome.Document.Text.Value,
            "The text after the mark should be decoded.");
    }

    /// <summary>
    /// Unit test to verify that a file without a byte-order mark that is valid UTF-8 is read as UTF-8.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_ValidUtf8_IsUtf8WithoutMark()
    {
        // Arrange (Given)
        this.WriteNote(new UTF8Encoding(false).GetBytes("Café beans – plant in May\n"));

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            CodePage.Utf8,
            outcome.Document!.Format.Encoding,
            "Valid UTF-8 should be read as UTF-8.");
        Assert.IsFalse(
            outcome.Document.Format.ByteOrderMark,
            "No mark should be recorded.");
        Assert.IsFalse(
            outcome.Document.ReadOnly,
            "The file should be editable.");
    }

    /// <summary>
    /// Unit test to verify that a file that is not valid UTF-8 falls back to the ANSI code page, and stays editable
    /// when that decodes it exactly.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_Windows1252_FallsBackToAnsiCodePage()
    {
        // Arrange (Given)
        this.WriteNote([0x43, 0x61, 0x66, 0xE9, 0x0D, 0x0A]);

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            new CodePage(1252),
            outcome.Document!.Format.Encoding,
            "Bytes that are not UTF-8 should be decoded in the fallback code page.");
        Assert.AreEqual(
            "Café\n",
            outcome.Document.Text.Value,
            "0xE9 should be é in Windows-1252.");
        Assert.IsFalse(
            outcome.Document.ReadOnly,
            "A file the code page decodes exactly should be editable.");
    }

    /// <summary>
    /// Unit test to verify that a file marked UTF-8 whose bytes are not valid UTF-8 opens read-only rather than being
    /// decoded lossily and then saved (PRD OPEN-9).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_InvalidAfterMark_OpensReadOnly()
    {
        // Arrange (Given)
        this.WriteNote([0xEF, 0xBB, 0xBF, 0x42, 0x65, 0xC3, 0x28, 0x6E]);

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.Loaded,
            outcome.Status,
            "The file should still open, so the user can read it.");
        Assert.IsTrue(
            outcome.Document!.ReadOnly,
            "Saving the replaced bytes would change the file, so it should be read-only.");
    }

    /// <summary>
    /// Unit test to verify that UTF-16 text without a byte-order mark is read as UTF-16, not refused as binary.
    /// </summary>
    /// <param name="bigEndian">Whether the text is big-endian.</param>
    /// <param name="codePage">The code page expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(false, 1200)]
    [DataRow(true, 1201)]
    public async Task ReadAsync_Utf16WithoutMark_IsUtf16(bool bigEndian, int codePage)
    {
        // Arrange (Given)
        this.WriteNote(new UnicodeEncoding(bigEndian, false).GetBytes("Water the beans.\r\nTwice a week.\r\n"));

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            new CodePage(codePage),
            outcome.Document?.Format.Encoding,
            "The zero bytes' pattern should identify UTF-16.");
        Assert.AreEqual(
            "Water the beans.\nTwice a week.\n",
            outcome.Document!.Text.Value,
            "The text should be decoded.");
    }

    /// <summary>
    /// Unit test to verify that bytes that are not text are refused (PRD OPEN-11).
    /// </summary>
    /// <param name="hex">The file's bytes, as hexadecimal.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("89504E470D0A1A0A0000000D49484452")]
    [DataRow("426561006E73")]
    [DataRow("504B0304140000000800")]
    public async Task ReadAsync_NotText_IsRefused(string hex)
    {
        // Arrange (Given)
        this.WriteNote(System.Convert.FromHexString(hex));

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.NotText,
            outcome.Status,
            "Zero bytes outside UTF-16 should be refused.");
        Assert.IsNull(
            outcome.Document,
            "No document should be built.");
    }

    /// <summary>
    /// Unit test to verify that a file of exactly 10 MB opens.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_ExactlyTenMegabytes_Opens()
    {
        // Arrange (Given)
        this.WriteNote(Enumerable.Repeat((byte)'a', (int)FileSize.Limit.Bytes).ToArray());

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.Loaded,
            outcome.Status,
            "A file at the limit should open (PRD OPEN-10).");
    }

    /// <summary>
    /// Unit test to verify that a file one byte over 10 MB is refused with its size, before it is read.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_OverTenMegabytes_IsTooLarge()
    {
        // Arrange (Given)
        this.WriteNote(Enumerable.Repeat((byte)'a', (int)FileSize.Limit.Bytes + 1).ToArray());

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(DocumentsAdapterTestHost.Note);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.TooLarge,
            outcome.Status,
            "A file over the limit should be refused (PRD OPEN-10).");
        Assert.AreEqual(
            new FileSize(FileSize.Limit.Bytes + 1),
            outcome.Size,
            "The refusal should carry the size the message names.");
    }

    /// <summary>
    /// Unit test to verify that a missing file is reported as not found.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_MissingFile_IsNotFound()
    {
        // Arrange (Given)
        DocumentPath missing = new DocumentPath(@"C:\garden\notes\gone.md");

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(missing);

        // Assert (Then)
        Assert.AreEqual(
            ReadStatus.NotFound,
            outcome.Status,
            "A missing file should be reported, not thrown.");
    }

    /// <summary>
    /// Unit test to verify that a file in a folder whose name begins with a period, marked hidden, reads like any
    /// other (PRD OPEN-12).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_HiddenDotFolder_ReadsLikeAnyOther()
    {
        // Arrange (Given)
        DocumentPath skill = new DocumentPath(@"C:\garden\.claude\skills\watering\SKILL.md");
        this._fileSystem!.AddFile(skill.Value, new MockFileData("# Watering\n"));
        this._fileSystem.File.SetAttributes(
            @"C:\garden\.claude",
            System.IO.FileAttributes.Directory | System.IO.FileAttributes.Hidden);

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(skill);

        // Assert (Then)
        Assert.AreEqual(
            "# Watering\n",
            outcome.Document?.Text.Value,
            "Hidden and dot folders should make no difference.");
    }

    /// <summary>
    /// Unit test to verify that a file reached through a directory link is read from, and reports, its real location
    /// (PRD OPEN-13).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_ThroughDirectoryLink_ReportsRealPath()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(@"C:\shared\skills\SKILL.md", new MockFileData("# Shared\n"));
        this._fileSystem.Directory.CreateDirectory(@"C:\garden");
        this._fileSystem.Directory.CreateSymbolicLink(@"C:\garden\skills", @"C:\shared\skills");

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(new DocumentPath(@"C:\garden\skills\SKILL.md"));

        // Assert (Then)
        Assert.AreEqual(
            new DocumentPath(@"C:\shared\skills\SKILL.md"),
            outcome.Document?.RealPath,
            "The document should know its real location.");
        Assert.AreEqual(
            "# Shared\n",
            outcome.Document!.Text.Value,
            "The real file should be read.");
    }

    /// <summary>
    /// Unit test to verify that a file read in a chosen encoding is read in it, whatever its bytes suggest, and is
    /// read-only when saving it would change its bytes (PRD EDIT-16).
    /// </summary>
    /// <param name="hex">The file's bytes, as hexadecimal.</param>
    /// <param name="codePage">The code page chosen.</param>
    /// <param name="text">The text expected.</param>
    /// <param name="readOnly">Whether the file should be read-only.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("E4E0", 1251, "\u0434\u0430", false, DisplayName = "Windows-1251")]
    [DataRow("93FA967B", 932, "\u65E5\u672C", false, DisplayName = "Shift-JIS")]
    [DataRow("FA54", 932, "?", true, DisplayName = "Shift-JIS bytes with no character")]
    [DataRow("EFBBBF426565", 65001, "Bee", false, DisplayName = "UTF-8, its mark skipped")]
    [DataRow("436166E9", 65001, "Caf\uFFFD", true, DisplayName = "Not valid UTF-8")]
    public async Task ReadAsync_ChosenEncoding_IsUsed(string hex, int codePage, string text, bool readOnly)
    {
        // Arrange (Given)
        this.WriteNote(System.Convert.FromHexString(hex));

        // Act (When)
        ReadOutcome outcome = await this._store!.ReadAsync(
            DocumentsAdapterTestHost.Note,
            new CodePage(codePage),
            CancellationToken.None);

        // Assert (Then)
        Assert.AreEqual(text, outcome.Document?.Text.Value, "The chosen encoding should decode the bytes.");
        Assert.AreEqual(new CodePage(codePage), outcome.Document!.Format.Encoding, "A save should keep to it.");
        Assert.AreEqual(readOnly, outcome.Document.ReadOnly, "Only a file a save would change should be read-only.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes the invented note's bytes.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    private void WriteNote(byte[] bytes)
    {
        this._fileSystem!.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData(bytes));
    }

    #endregion Private Methods
}
