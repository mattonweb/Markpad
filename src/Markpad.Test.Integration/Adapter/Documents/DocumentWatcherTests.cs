namespace Markpad.Test.Integration.Adapter.Documents;

using System;
using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying how the document watcher reports changes to a real file: edits by
/// another program, deletion, Markpad's own saves and timestamp-only touches (PRD SAVE-5, SAVE-6, SAVE-8).
/// </summary>
[TestClass]
public sealed class DocumentWatcherTests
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
    /// The store that reads and saves the watched file.
    /// </summary>
    private IDocumentStore? _store;

    /// <summary>
    /// The watcher under test.
    /// </summary>
    private IDocumentWatcher? _watcher;

    /// <summary>
    /// Creates the temporary folder and the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        this._provider = DocumentsAdapterHost.CreateProvider(this._folder);
        this._store = this._provider.GetRequiredService<IDocumentStore>();
        this._watcher = this._provider.GetRequiredService<IDocumentWatcher>();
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
    /// Unit test to verify that another program's edit is reported with the file's new content and hash.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Watch_ExternalEdit_ReportsChangedWithNewHash()
    {
        // Arrange (Given)
        LoadedDocument loaded = await this.CreateAndReadAsync("plan.md", "Beans\n");
        TaskCompletionSource<DiskChange> reported = new TaskCompletionSource<DiskChange>();

        // Act (When)
        using (this._watcher!.Watch(loaded.RealPath, change => Report(reported, change)))
        {
            await File.WriteAllTextAsync(loaded.RealPath.Value, "Peas\n");
            DiskChange change = await reported.Task.WaitAsync(DocumentsAdapterHost.WatchTimeout);

            // Assert (Then)
            Assert.AreEqual(
                DiskChangeKind.Changed,
                change.Kind,
                "The edit should be reported as a change.");
            Assert.AreEqual(
                "Peas\n",
                change.Document!.Text.Value,
                "The change should carry the new text.");
            Assert.AreNotEqual(
                loaded.Hash,
                change.Document.Hash,
                "The new content should have a new hash.");
        }
    }

    /// <summary>
    /// Unit test to verify that deleting the file is reported.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Watch_Deleted_ReportsDeleted()
    {
        // Arrange (Given)
        LoadedDocument loaded = await this.CreateAndReadAsync("plan.md", "Beans\n");
        TaskCompletionSource<DiskChange> reported = new TaskCompletionSource<DiskChange>();

        // Act (When)
        using (this._watcher!.Watch(loaded.RealPath, change => Report(reported, change)))
        {
            File.Delete(loaded.RealPath.Value);
            DiskChange change = await reported.Task.WaitAsync(DocumentsAdapterHost.WatchTimeout);

            // Assert (Then)
            Assert.AreEqual(
                DiskChangeKind.Deleted,
                change.Kind,
                "The deletion should be reported.");
        }
    }

    /// <summary>
    /// Unit test to verify that Markpad's own save, and a touch that changes only the timestamp, report nothing or
    /// a hash the caller already knows, so neither shows a bar (PRD SAVE-6).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Watch_SelfSaveAndTouch_ReportOnlyKnownHashes()
    {
        // Arrange (Given)
        LoadedDocument loaded = await this.CreateAndReadAsync("plan.md", "Beans\n");
        SaveOutcome saved;
        TaskCompletionSource<DiskChange> reported = new TaskCompletionSource<DiskChange>();

        // Act (When)
        using (this._watcher!.Watch(loaded.RealPath, change => Report(reported, change)))
        {
            saved = await this._store!.SaveAsync(loaded.RealPath, new SessionText("Peas\n"), loaded.Format);
            File.SetLastWriteTimeUtc(loaded.RealPath.Value, DateTime.UtcNow.AddMinutes(1));
            await Task.Delay(DocumentsAdapterHost.QuietPeriod);
        }

        // Assert (Then)
        Assert.IsTrue(
            !reported.Task.IsCompleted || reported.Task.Result.Document?.Hash == saved.Hash,
            "Any change reported should carry the hash Markpad saved.");
    }

    /// <summary>
    /// Unit test to verify that an edit made through a junction is reported for the real file (PRD OPEN-13).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Watch_EditThroughJunction_ReportsRealFile()
    {
        // Arrange (Given)
        LoadedDocument loaded = await this.CreateAndReadAsync(@"shared\SKILL.md", "# Shared\n");
        string link = this._folder!.Combine(".skills");
        this._folder.CreateJunction(link, this._folder.Combine("shared"));
        TaskCompletionSource<DiskChange> reported = new TaskCompletionSource<DiskChange>();

        // Act (When)
        using (this._watcher!.Watch(loaded.RealPath, change => Report(reported, change)))
        {
            await File.WriteAllTextAsync(Path.Combine(link, "SKILL.md"), "# Edited\n");
            DiskChange change = await reported.Task.WaitAsync(DocumentsAdapterHost.WatchTimeout);

            // Assert (Then)
            Assert.AreEqual(
                "# Edited\n",
                change.Document!.Text.Value,
                "The edit through the junction should be reported with the new text.");
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Records the first change reported.
    /// </summary>
    /// <param name="reported">The source the test awaits.</param>
    /// <param name="change">The change.</param>
    /// <returns>A completed task.</returns>
    private static Task Report(TaskCompletionSource<DiskChange> reported, DiskChange change)
    {
        reported.TrySetResult(change);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a file in the temporary folder and reads it.
    /// </summary>
    /// <param name="relative">The file's path inside the folder.</param>
    /// <param name="text">The file's text.</param>
    /// <returns>The file as read.</returns>
    private async Task<LoadedDocument> CreateAndReadAsync(string relative, string text)
    {
        string path = this._folder!.Combine(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? this._folder.Path);
        await File.WriteAllTextAsync(path, text);
        ReadOutcome read = await this._store!.ReadAsync(new DocumentPath(path));
        return read.Document!;
    }

    #endregion Private Methods
}
