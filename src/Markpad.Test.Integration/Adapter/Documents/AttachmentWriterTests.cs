namespace Markpad.Test.Integration.Adapter.Documents;

using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying how the attachment writer writes pasted images in a real folder: a new
/// file under a free name, and never one that replaces another (PRD IMG-9, docs/SDD.md section 5.4).
/// </summary>
[TestClass]
public sealed class AttachmentWriterTests
{
    /// <summary>
    /// The bytes of the invented image each test writes.
    /// </summary>
    private static readonly byte[] Image = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>
    /// The test's temporary folder.
    /// </summary>
    private TemporaryFolder? _folder;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The writer under test.
    /// </summary>
    private IAttachmentWriter? _writer;

    /// <summary>
    /// Creates the temporary folder and the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        this._provider = DocumentsAdapterHost.CreateProvider(this._folder);
        this._writer = this._provider.GetRequiredService<IAttachmentWriter>();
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
    /// Unit test to verify that writing the same name twice gives two files, the first untouched, and leaves no
    /// temporary file in the folder.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task WriteAsync_SameNameTwice_WritesSecondUnderNumber()
    {
        // Arrange (Given)
        FolderPath assets = new FolderPath(this._folder!.Combine("assets"));
        AttachmentName name = new AttachmentName("Pasted image 20261205141500.png");
        DocumentPath? first = await this._writer!.WriteAsync(assets, name, Image);

        // Act (When)
        DocumentPath? second = await this._writer.WriteAsync(assets, name, [1, 2, 3]);

        // Assert (Then)
        Assert.AreEqual(
            Path.Combine(assets.Value, "Pasted image 20261205141500 2.png"),
            second?.Value,
            "The second image should take the next number.");
        CollectionAssert.AreEqual(
            Image,
            await File.ReadAllBytesAsync(first!.Value.Value),
            "The first image should be untouched.");
        Assert.HasCount(
            2,
            Directory.GetFiles(assets.Value),
            "The folder should hold the two images and nothing else.");
    }

    #endregion Public Methods
}
