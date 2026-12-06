namespace Markpad.Test.Integration.Adapter.Documents;

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying how the folder reader lists a real folder: hidden files listed, and the
/// files Windows marks as system files, such as <c>desktop.ini</c>, left out.
/// </summary>
[TestClass]
public sealed class FolderReaderTests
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
    /// The reader under test.
    /// </summary>
    private IFolderReader? _reader;

    /// <summary>
    /// Creates the temporary folder and the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        this._provider = DocumentsAdapterHost.CreateProvider(this._folder);
        this._reader = this._provider.GetRequiredService<IFolderReader>();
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
    /// Unit test to verify that a hidden file is listed and a system file is not.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ListAsync_HiddenAndSystemFiles_ListsOnlyHidden()
    {
        // Arrange (Given)
        string plan = this._folder!.Combine("plan.md");
        string hidden = this._folder.Combine(".draft.md");
        string system = this._folder.Combine("desktop.ini");
        await File.WriteAllTextAsync(plan, "# Plan");
        await File.WriteAllTextAsync(hidden, "# Draft");
        await File.WriteAllTextAsync(system, "[.ShellClassInfo]");
        File.SetAttributes(hidden, FileAttributes.Hidden);
        File.SetAttributes(system, FileAttributes.Hidden | FileAttributes.System);

        // Act (When)
        FolderListing? listing = await this._reader!.ListAsync(new FolderPath(this._folder.Path));

        // Assert (Then)
        Assert.IsNotNull(listing, "The folder should be listed.");
        CollectionAssert.AreEquivalent(
            new[] { plan, hidden },
            listing.Files.Select(static file => file.Value).ToArray(),
            "A hidden file should be listed, and a system file should not.");
    }

    #endregion Public Methods
}
