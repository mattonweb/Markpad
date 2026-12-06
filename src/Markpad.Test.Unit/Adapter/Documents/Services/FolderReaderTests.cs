namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="FolderReader"/> lists a folder for the folder list.
/// </summary>
[TestClass]
public sealed class FolderReaderTests
{
    /// <summary>
    /// The invented folder each test lists.
    /// </summary>
    private static readonly FolderPath Garden = new FolderPath(@"C:\garden");

    /// <summary>
    /// The fake file system.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The reader under test.
    /// </summary>
    private IFolderReader? _reader;

    /// <summary>
    /// Builds the reader over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = DocumentsAdapterTestHost.CreateProvider(this._fileSystem);
        this._reader = this._provider.GetRequiredService<IFolderReader>();
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a folder lists the folders and files directly in it, hidden ones included, and not
    /// what its folders hold.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ListAsync_Folder_ListsFoldersAndFilesDirectlyInIt()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(@"C:\garden\plan.md", new MockFileData("# Plan"));
        this._fileSystem.AddFile(@"C:\garden\beds\roses.md", new MockFileData("# Roses"));
        this._fileSystem.AddDirectory(@"C:\garden\.notes");
        this._fileSystem.File.SetAttributes(@"C:\garden\.notes", FileAttributes.Directory | FileAttributes.Hidden);

        // Act (When)
        FolderListing? listing = await this._reader!.ListAsync(Garden);

        // Assert (Then)
        Assert.IsNotNull(listing, "The folder should be listed.");
        CollectionAssert.AreEquivalent(
            new[] { @"C:\garden\.notes", @"C:\garden\beds" },
            listing.Folders.Select(static folder => folder.Value).ToArray(),
            "The folders directly in the folder should be listed, hidden ones included.");
        CollectionAssert.AreEqual(
            new[] { @"C:\garden\plan.md" },
            listing.Files.Select(static file => file.Value).ToArray(),
            "Only the files directly in the folder should be listed.");
    }

    /// <summary>
    /// Unit test to verify that a missing folder gives no listing rather than an exception.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ListAsync_MissingFolder_ReturnsNull()
    {
        // Arrange (Given)
        FolderPath missing = new FolderPath(@"C:\orchard");

        // Act (When)
        FolderListing? listing = await this._reader!.ListAsync(missing);

        // Assert (Then)
        Assert.IsNull(listing, "A missing folder should give no listing.");
    }

    #endregion Public Methods
}
