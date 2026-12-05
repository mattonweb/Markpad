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
/// Contains unit tests for verifying how <see cref="SessionStore"/> keeps tabs and their unsaved text (PRD SESS-1 to
/// SESS-7, docs/SDD.md section 5.6).
/// </summary>
[TestClass]
public sealed class SessionStoreTests
{
    /// <summary>
    /// The session folder the test host's options name.
    /// </summary>
    private const string Folder = @"C:\Users\gardener\AppData\Local\Markpad\Session";

    /// <summary>
    /// A saved tab, showing the invented note.
    /// </summary>
    private static readonly TabState SavedTab = new TabState
    {
        Id = new TabId(new Guid("0b6f3c1e-2a4d-4e8f-9a7b-1c2d3e4f5a6b")),
        Path = DocumentsAdapterTestHost.Note,
        Mode = TabMode.LivePreview,
        Cursor = new TextPosition(12),
        ScrollTop = new TextPosition(4),
        Hash = new ContentHash(new string('a', 64)),
        Unsaved = false,
    };

    /// <summary>
    /// An untitled tab with unsaved text.
    /// </summary>
    private static readonly TabState UntitledTab = new TabState
    {
        Id = new TabId(new Guid("7d8e9f00-1a2b-4c3d-8e4f-5a6b7c8d9e0f")),
        Mode = TabMode.PlainText,
        Cursor = new TextPosition(0),
        ScrollTop = new TextPosition(0),
        Unsaved = true,
    };

    /// <summary>
    /// The fake file system the store writes to.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The store under test.
    /// </summary>
    private ISessionStore? _store;

    /// <summary>
    /// Registers the adapter over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = DocumentsAdapterTestHost.CreateProvider(this._fileSystem);
        this._store = this._provider.GetRequiredService<ISessionStore>();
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
    /// Unit test to verify that a written tab list reads back with its order, selection, modes, positions, paths and
    /// hashes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadSessionAsync_AfterWrite_GivesSameTabs()
    {
        // Arrange (Given)
        SessionState written = new SessionState { Tabs = [SavedTab, UntitledTab], Selected = UntitledTab.Id };
        await this._store!.WriteSessionAsync(written);

        // Act (When)
        SessionState read = await this._store.ReadSessionAsync();

        // Assert (Then)
        CollectionAssert.AreEqual(
            written.Tabs.ToArray(),
            read.Tabs.ToArray(),
            "Every tab should read back as written, in order.");
        Assert.AreEqual(
            UntitledTab.Id,
            read.Selected,
            "The selected tab should read back.");
        Assert.IsTrue(
            this._fileSystem!.File.Exists(Folder + @"\session.json"),
            "The list should be in the session folder.");
    }

    /// <summary>
    /// Unit test to verify that a missing, damaged or foreign tab list reads as no tabs.
    /// </summary>
    /// <param name="content">The file's content, or <see langword="null"/> for no file.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(null)]
    [DataRow("{ not json")]
    [DataRow("null")]
    [DataRow("""{"format":2,"tabs":[]}""")]
    [DataRow("""{"format":1,"tabs":[{"id":"zz","mode":"source","cursor":0,"scrollTop":0,"unsaved":false}]}""")]
    [DataRow("""{"format":1,"tabs":[{"id":"0b6f3c1e2a4d4e8f9a7b1c2d3e4f5a6b","mode":"source"}]}""")]
    public async Task ReadSessionAsync_MissingOrDamaged_IsEmpty(string? content)
    {
        // Arrange (Given)
        if (content is not null)
        {
            this._fileSystem!.AddFile(Folder + @"\session.json", new MockFileData(content));
        }

        // Act (When)
        SessionState read = await this._store!.ReadSessionAsync();

        // Assert (Then)
        Assert.AreEqual(
            0,
            read.Tabs.Length,
            "A store that cannot be read should restore no tabs rather than fail.");
    }

    /// <summary>
    /// Unit test to verify that a tab's unsaved text reads back with its format and line endings.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadTextAsync_AfterWrite_GivesSameTextAndFormat()
    {
        // Arrange (Given)
        DocumentText split = LineEndingCodec.Split("Beans\r\nPeas\nSow\r\n");
        UnsavedText written = new UnsavedText
        {
            Text = split.Text,
            Format = new TextFormat
            {
                Encoding = CodePage.Utf16LittleEndian,
                ByteOrderMark = true,
                LineEndings = split.LineEndings,
            },
        };
        await this._store!.WriteTextAsync(UntitledTab.Id, written);

        // Act (When)
        UnsavedText? read = await this._store.ReadTextAsync(UntitledTab.Id);

        // Assert (Then)
        Assert.AreEqual(
            written,
            read,
            "The text, encoding, byte-order mark and line endings should read back as written.");
    }

    /// <summary>
    /// Unit test to verify that deleting a tab's text removes its file, and deleting text a tab does not have does
    /// nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task DeleteText_WrittenAndMissing_LeavesNoText()
    {
        // Arrange (Given)
        UnsavedText text = new UnsavedText { Text = new SessionText("Beans"), Format = Utf8() };
        await this._store!.WriteTextAsync(UntitledTab.Id, text);

        // Act (When)
        this._store.DeleteText(UntitledTab.Id);
        this._store.DeleteText(SavedTab.Id);

        // Assert (Then)
        Assert.IsNull(
            await this._store.ReadTextAsync(UntitledTab.Id),
            "The deleted text should be gone.");
    }

    /// <summary>
    /// Unit test to verify that orphan removal deletes text for tabs the session does not list and any leftover
    /// temporary file, and keeps the listed tabs' text.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RemoveOrphans_UnlistedFiles_AreDeleted()
    {
        // Arrange (Given)
        UnsavedText text = new UnsavedText { Text = new SessionText("Beans"), Format = Utf8() };
        await this._store!.WriteTextAsync(UntitledTab.Id, text);
        await this._store.WriteTextAsync(SavedTab.Id, text);
        this._fileSystem!.AddFile(Folder + @"\tabs\.0b6f.json.markpad-save", new MockFileData("{"));
        SessionState session = new SessionState { Tabs = [UntitledTab], Selected = UntitledTab.Id };

        // Act (When)
        this._store.RemoveOrphans(session);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Folder + @"\tabs\" + UntitledTab.Id + ".json" },
            this._fileSystem.Directory.GetFiles(Folder + @"\tabs"),
            "Only the listed tab's text should remain.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds the format of a UTF-8 file with no line breaks.
    /// </summary>
    /// <returns>The format.</returns>
    private static TextFormat Utf8()
    {
        return new TextFormat { Encoding = CodePage.Utf8, ByteOrderMark = false, LineEndings = LineEndings.None };
    }

    #endregion Private Methods
}
