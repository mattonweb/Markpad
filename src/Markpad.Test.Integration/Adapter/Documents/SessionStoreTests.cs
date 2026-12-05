namespace Markpad.Test.Integration.Adapter.Documents;

using System;
using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying that the session store's writes are atomic in a real folder
/// (docs/SDD.md section 5.6).
/// </summary>
[TestClass]
public sealed class SessionStoreTests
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
    private ISessionStore? _store;

    /// <summary>
    /// Creates the temporary folder and the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        this._provider = DocumentsAdapterHost.CreateProvider(this._folder);
        this._store = this._provider.GetRequiredService<ISessionStore>();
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
    /// Unit test to verify that a session write that cannot replace the file, here because another program holds it
    /// open, reports the failure and leaves the previous list readable.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task WriteSessionAsync_FileHeldOpen_LeavesPreviousVersion()
    {
        // Arrange (Given)
        TabState first = Tab(new Guid("3c4d5e6f-7a8b-4c9d-8e0f-1a2b3c4d5e6f"));
        TabState second = Tab(new Guid("9e8d7c6b-5a4f-4e3d-9c2b-1a0f9e8d7c6b"));
        await this._store!.WriteSessionAsync(new SessionState { Tabs = [first], Selected = first.Id });
        bool written;

        // Act (When)
        string path = this._folder!.Combine(@"session\session.json");
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            written = await this._store.WriteSessionAsync(new SessionState { Tabs = [second], Selected = second.Id });
        }

        // Assert (Then)
        SessionState read = await this._store.ReadSessionAsync();
        Assert.IsFalse(
            written,
            "The write should report that it failed.");
        Assert.AreEqual(
            first.Id,
            read.Selected,
            "The previous list should still be readable.");
        CollectionAssert.AreEqual(
            new[] { this._folder.Combine(@"session\session.json") },
            Directory.GetFiles(this._folder.Combine("session")),
            "No temporary file should remain.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds an untitled tab.
    /// </summary>
    /// <param name="id">The tab's identifier.</param>
    /// <returns>The tab.</returns>
    private static TabState Tab(Guid id)
    {
        return new TabState
        {
            Id = new TabId(id),
            Mode = TabMode.Source,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Unsaved = true,
        };
    }

    #endregion Private Methods
}
