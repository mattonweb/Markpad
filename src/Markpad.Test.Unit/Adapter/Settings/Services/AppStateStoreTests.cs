namespace Markpad.Test.Unit.Adapter.Settings.Services;

using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Settings.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="AppStateStore"/> keeps the app state in <c>state.json</c>
/// (docs/SDD.md section 7).
/// </summary>
[TestClass]
public sealed class AppStateStoreTests
{
    /// <summary>
    /// An invented note in the invented user's garden folder.
    /// </summary>
    private static readonly RecentFile Plan = new RecentFile(@"C:\garden\notes\plan.md");

    /// <summary>
    /// Another invented note.
    /// </summary>
    private static readonly RecentFile Seeds = new RecentFile(@"C:\garden\notes\seeds.md");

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
    private IAppStateStore? _store;

    #region Public Methods

    /// <summary>
    /// Registers the adapter over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = SettingsTestHost.CreateProvider(this._fileSystem);
        this._store = this._provider.GetRequiredService<IAppStateStore>();
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    /// <summary>
    /// Unit test to verify that a first run, with no state file, reads as the empty state.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_NoFile_IsEmpty()
    {
        // Arrange (Given)
        IAppStateStore store = this._store!;

        // Act (When)
        AppState state = await store.ReadAsync();

        // Assert (Then)
        Assert.IsEmpty(
            state.RecentFiles,
            "A first run should have no recent files.");
    }

    /// <summary>
    /// Unit test to verify that the recent files written are read back in the same order, and that the write creates
    /// the state folder and leaves no pending file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task UpdateAsync_ThenRead_KeepsOrder()
    {
        // Arrange (Given)
        IAppStateStore store = this._store!;

        // Act (When)
        bool saved = await store.UpdateAsync(state => state.WithRecentFiles([Seeds, Plan]));
        AppState read = await store.ReadAsync();

        // Assert (Then)
        Assert.IsTrue(
            saved,
            "The write should succeed.");
        CollectionAssert.AreEqual(
            new[] { Seeds, Plan },
            read.RecentFiles.ToArray(),
            "The files should come back most recent first.");
        Assert.IsFalse(
            this._fileSystem!.File.Exists(SettingsTestHost.StatePath + ".pending"),
            "No pending file should remain.");
    }

    /// <summary>
    /// Unit test to verify that a state file that is not valid JSON reads as the empty state.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_MalformedFile_IsEmpty()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(SettingsTestHost.StatePath, new MockFileData("{ \"recentFiles\": [ "));

        // Act (When)
        AppState state = await this._store!.ReadAsync();

        // Assert (Then)
        Assert.IsEmpty(
            state.RecentFiles,
            "A damaged file should cost only the list.");
    }

    /// <summary>
    /// Unit test to verify that entries that are not fully qualified paths are skipped, and the rest kept.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_BadEntries_AreSkipped()
    {
        // Arrange (Given)
        string json = "{ \"format\": 1, \"recentFiles\": [ \"notes\\\\plan.md\", null, \"\", "
            + "\"C:\\\\garden\\\\notes\\\\seeds.md\" ] }";
        this._fileSystem!.AddFile(SettingsTestHost.StatePath, new MockFileData(json));

        // Act (When)
        AppState state = await this._store!.ReadAsync();

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Seeds },
            state.RecentFiles.ToArray(),
            "Only the fully qualified path should be kept.");
    }

    /// <summary>
    /// Unit test to verify that a first run hides the outline, at the default width it opens at.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_NoFile_HidesTheOutline()
    {
        // Arrange (Given)
        IAppStateStore store = this._store!;

        // Act (When)
        AppState state = await store.ReadAsync();

        // Assert (Then)
        Assert.AreEqual(
            new OutlineLayout { Shown = false, Width = OutlineWidth.Default },
            state.Outline,
            "A first run should hide the outline, at the default width.");
    }

    /// <summary>
    /// Unit test to verify that the outline's layout is read back as written, and that writing it keeps the recent
    /// files another update wrote.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task UpdateAsync_Outline_KeepsTheRecentFiles()
    {
        // Arrange (Given)
        IAppStateStore store = this._store!;
        OutlineLayout hidden = new OutlineLayout { Shown = false, Width = new OutlineWidth(310) };
        await store.UpdateAsync(state => state.WithRecentFiles([Plan]));

        // Act (When)
        await store.UpdateAsync(state => state.WithOutline(hidden));
        AppState read = await store.ReadAsync();

        // Assert (Then)
        Assert.AreEqual(
            hidden,
            read.Outline,
            "The outline should come back hidden, at the width it had.");
        CollectionAssert.AreEqual(
            new[] { Plan },
            read.RecentFiles.ToArray(),
            "Writing the outline should keep the recent files.");
    }

    /// <summary>
    /// Unit test to verify that an outline width outside the kept range reads as the nearest width in it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ReadAsync_OutlineTooNarrow_IsWidened()
    {
        // Arrange (Given)
        string json = "{ \"format\": 1, \"outline\": { \"shown\": true, \"width\": 3 } }";
        this._fileSystem!.AddFile(SettingsTestHost.StatePath, new MockFileData(json));

        // Act (When)
        AppState state = await this._store!.ReadAsync();

        // Assert (Then)
        Assert.AreEqual(
            OutlineWidth.Narrowest,
            state.Outline.Width.Pixels,
            "A width the splitter could not keep should come back as the narrowest.");
    }

    /// <summary>
    /// Unit test to verify that the zoom level is kept, alongside the outline written before it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task UpdateAsync_Zoom_KeepsTheOutline()
    {
        // Arrange (Given)
        IAppStateStore store = this._store!;
        OutlineLayout shown = new OutlineLayout { Shown = true, Width = new OutlineWidth(310) };
        await store.UpdateAsync(state => state.WithOutline(shown));

        // Act (When)
        await store.UpdateAsync(state => state.WithZoom(new ZoomLevel(125)));
        AppState read = await store.ReadAsync();

        // Assert (Then)
        Assert.AreEqual(
            125,
            read.Zoom.Percent,
            "The zoom level should come back as it was left.");
        Assert.AreEqual(
            shown,
            read.Outline,
            "Writing the zoom should keep the outline.");
    }

    /// <summary>
    /// Unit test to verify that a state file without a zoom, or with one out of range, reads as a level Markpad keeps.
    /// </summary>
    /// <param name="zoom">The file's zoom entry, or an empty string for none.</param>
    /// <param name="expected">The level read.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("", 100)]
    [DataRow(", \"zoom\": 10", ZoomLevel.Smallest)]
    [DataRow(", \"zoom\": 900", ZoomLevel.Largest)]
    public async Task ReadAsync_Zoom_IsAKeptLevel(string zoom, int expected)
    {
        // Arrange (Given)
        string json = "{ \"format\": 1" + zoom + " }";
        this._fileSystem!.AddFile(SettingsTestHost.StatePath, new MockFileData(json));

        // Act (When)
        AppState state = await this._store!.ReadAsync();

        // Assert (Then)
        Assert.AreEqual(
            expected,
            state.Zoom.Percent,
            "A missing or out-of-range zoom should read as the nearest level Markpad keeps.");
    }

    #endregion Public Methods
}
