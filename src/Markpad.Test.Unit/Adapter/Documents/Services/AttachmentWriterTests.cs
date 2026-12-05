namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="AttachmentWriter"/> writes a pasted or dropped image under a free
/// name (PRD IMG-9, docs/SDD.md section 5.4).
/// </summary>
[TestClass]
public sealed class AttachmentWriterTests
{
    /// <summary>
    /// The attachment folder beside the invented note.
    /// </summary>
    private static readonly FolderPath Assets = new FolderPath(@"C:\garden\notes\assets");

    /// <summary>
    /// The bytes of the invented image each test writes.
    /// </summary>
    private static readonly byte[] Image = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>
    /// The fake file system.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The writer under test.
    /// </summary>
    private IAttachmentWriter? _writer;

    /// <summary>
    /// Builds the writer over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = DocumentsAdapterTestHost.CreateProvider(this._fileSystem);
        this._writer = this._provider.GetRequiredService<IAttachmentWriter>();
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
    /// Unit test to verify that an image is written under its own name, in a folder created for it, with no
    /// temporary file left beside it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task WriteAsync_MissingFolder_CreatesFolderAndWritesFile()
    {
        // Arrange (Given)
        AttachmentName name = new AttachmentName("bed plan.png");

        // Act (When)
        DocumentPath? written = await this._writer!.WriteAsync(Assets, name, Image);

        // Assert (Then)
        Assert.AreEqual(
            @"C:\garden\notes\assets\bed plan.png",
            written?.Value,
            "The image should be written under its own name.");
        CollectionAssert.AreEqual(
            Image,
            await this._fileSystem!.File.ReadAllBytesAsync(written!.Value.Value),
            "The file should hold the image's bytes.");
        Assert.HasCount(
            1,
            this._fileSystem.Directory.GetFiles(Assets.Value),
            "No temporary file should be left in the folder.");
    }

    /// <summary>
    /// Unit test to verify that a taken name gets the first free number, and the file that had it is untouched.
    /// </summary>
    /// <param name="taken">The names already in the folder.</param>
    /// <param name="expected">The name the image should be written under.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(new[] { "plan.png" }, "plan 2.png")]
    [DataRow(new[] { "plan.png", "plan 2.png" }, "plan 3.png")]
    [DataRow(new[] { "plan.png", "plan 3.png" }, "plan 2.png")]
    public async Task WriteAsync_TakenName_WritesNextNumber(string[] taken, string expected)
    {
        // Arrange (Given)
        foreach (string file in taken)
        {
            this._fileSystem!.AddFile(Assets.Value + @"\" + file, new MockFileData("old"));
        }

        // Act (When)
        DocumentPath? written = await this._writer!.WriteAsync(Assets, new AttachmentName("plan.png"), Image);

        // Assert (Then)
        Assert.AreEqual(
            Assets.Value + @"\" + expected,
            written?.Value,
            "The image should take the first number not taken.");
        Assert.AreEqual(
            "old",
            await this._fileSystem!.File.ReadAllTextAsync(Assets.Value + @"\plan.png"),
            "The file that had the name should be untouched.");
    }

    /// <summary>
    /// Unit test to verify that a folder of the image's name counts as taken.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task WriteAsync_FolderOfSameName_WritesNextNumber()
    {
        // Arrange (Given)
        this._fileSystem!.AddDirectory(Assets.Value + @"\plan.png");

        // Act (When)
        DocumentPath? written = await this._writer!.WriteAsync(Assets, new AttachmentName("plan.png"), Image);

        // Assert (Then)
        Assert.AreEqual(
            Assets.Value + @"\plan 2.png",
            written?.Value,
            "A folder of the name should count as taken.");
    }

    /// <summary>
    /// Unit test to verify that a name holding a folder or nothing is refused.
    /// </summary>
    /// <param name="value">The name.</param>
    [TestMethod]
    [DataRow(@"assets\plan.png")]
    [DataRow("..")]
    [DataRow(" ")]
    public void AttachmentName_NotAFileName_Throws(string value)
    {
        // Arrange (Given)
        // Act (When)
        // Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new AttachmentName(value),
            "A name must be one file name.");
    }

    #endregion Public Methods
}
