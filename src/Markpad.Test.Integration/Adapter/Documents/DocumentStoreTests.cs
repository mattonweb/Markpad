namespace Markpad.Test.Integration.Adapter.Documents;

using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying how the document store reads and saves files in a real folder: atomic
/// replacement, a refused save, and a file reached through a junction (PRD SAVE-1, OPEN-12, OPEN-13).
/// </summary>
[TestClass]
public sealed class DocumentStoreTests
{
    /// <summary>
    /// The test's temporary folder.
    /// </summary>
    private TemporaryFolder? _folder;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The store under test.
    /// </summary>
    private IDocumentStore? _store;

    /// <summary>
    /// Creates the temporary folder and the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        this._provider = DocumentsAdapterHost.CreateProvider(this._folder);
        this._store = this._provider.GetRequiredService<IDocumentStore>();
    }

    /// <summary>
    /// Disposes the adapter and deletes the temporary folder after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
        this._folder?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that saving over a file replaces its content and leaves only the file in its folder.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_ExistingFile_ReplacesContentAndLeavesNoTemporaryFile()
    {
        // Arrange (Given)
        string path = this._folder!.Combine("plan.md");
        await File.WriteAllTextAsync(path, "Beans\r\n");
        ReadOutcome read = await this._store!.ReadAsync(new DocumentPath(path));

        // Act (When)
        SaveOutcome saved = await this._store.SaveAsync(
            new DocumentPath(path),
            new SessionText("Peas\n"),
            read.Document!.Format);

        // Assert (Then)
        Assert.AreEqual(
            SaveStatus.Saved,
            saved.Status,
            "The save should succeed.");
        Assert.AreEqual(
            "Peas\r\n",
            await File.ReadAllTextAsync(path),
            "The file should hold the new text with its CRLF ending.");
        CollectionAssert.AreEqual(
            new[] { path },
            Directory.GetFiles(this._folder.Path),
            "No temporary file should remain.");
    }

    /// <summary>
    /// Unit test to verify that a save Windows refuses, here to a read-only file, reports the refusal and leaves the
    /// file as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_ReadOnlyFile_IsRefusedAndFileUntouched()
    {
        // Arrange (Given)
        string path = this._folder!.Combine("plan.md");
        await File.WriteAllTextAsync(path, "Beans\n");
        ReadOutcome read = await this._store!.ReadAsync(new DocumentPath(path));
        File.SetAttributes(path, FileAttributes.ReadOnly);

        // Act (When)
        SaveOutcome saved = await this._store.SaveAsync(
            new DocumentPath(path),
            new SessionText("Peas\n"),
            read.Document!.Format);

        // Assert (Then)
        Assert.AreEqual(
            SaveStatus.Refused,
            saved.Status,
            "A read-only file should refuse the save.");
        Assert.AreEqual(
            "Beans\n",
            await File.ReadAllTextAsync(path),
            "The file should be untouched.");
        CollectionAssert.AreEqual(
            new[] { path },
            Directory.GetFiles(this._folder.Path),
            "No temporary file should remain.");
    }

    /// <summary>
    /// Unit test to verify that a file opened through a junction inside a folder whose name begins with a period is
    /// read from and saved to its real path, and the junction survives (PRD OPEN-12, OPEN-13).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task SaveAsync_ThroughJunction_WritesRealFileAndKeepsJunction()
    {
        // Arrange (Given)
        string target = this._folder!.Combine(@"shared\skills");
        string real = Path.Combine(target, "SKILL.md");
        string link = this._folder.Combine(@".claude\skills");
        Directory.CreateDirectory(target);
        Directory.CreateDirectory(this._folder.Combine(".claude"));
        await File.WriteAllTextAsync(real, "# Shared skill\n");
        this._folder.CreateJunction(link, target);
        DocumentPath opened = new DocumentPath(Path.Combine(link, "SKILL.md"));
        ReadOutcome read = await this._store!.ReadAsync(opened);

        // Act (When)
        SaveOutcome saved = await this._store.SaveAsync(opened, new SessionText("# Edited\n"), read.Document!.Format);

        // Assert (Then)
        Assert.AreEqual(
            new DocumentPath(real),
            read.Document.RealPath,
            "The read should report the real path.");
        Assert.AreEqual(
            SaveStatus.Saved,
            saved.Status,
            "The save should succeed.");
        Assert.AreEqual(
            "# Edited\n",
            await File.ReadAllTextAsync(real),
            "The real file should hold the new text.");
        Assert.IsNotNull(
            new DirectoryInfo(link).LinkTarget,
            "The junction should still be a junction.");
    }

    #endregion Public Methods
}
