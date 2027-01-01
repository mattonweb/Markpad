namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="DroppedFiles"/> class (PRD OPEN-5).
/// </summary>
[TestClass]
public sealed class DroppedFilesTests
{
    /// <summary>
    /// The files opened, in order.
    /// </summary>
    private readonly List<string> _opened = [];

    /// <summary>
    /// Knows one folder, <c>C:\garden\beds</c>.
    /// </summary>
    private readonly FakeFolderReader _folders = new FakeFolderReader
    {
        Listings = { [new FolderPath(@"C:\garden\beds")] = new FolderListing { Folders = [], Files = [] } },
    };

    /// <summary>
    /// The notice bar the class under test writes to.
    /// </summary>
    private readonly NoticeBarViewModel _notice = new NoticeBarViewModel(static _ => Task.FromResult(true));

    #region Public Methods

    /// <summary>
    /// Unit test to verify that every file dropped together opens, so the last one is left showing.
    /// </summary>
    [TestMethod]
    public async Task OpenAsync_SeveralFiles_OpensEachInOrder()
    {
        // Arrange (Given)
        DroppedFiles dropped = this.Create();

        // Act (When)
        await dropped.OpenAsync([new DocumentPath(@"C:\garden\plan.md"), new DocumentPath(@"C:\garden\log.txt")]);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { @"C:\garden\plan.md", @"C:\garden\log.txt" },
            this._opened.ToArray(),
            "Each file should open, in the order dropped.");
        Assert.AreEqual(string.Empty, this._notice.Message, "Nothing should be said about files that open.");
    }

    /// <summary>
    /// Unit test to verify that a folder is not opened as if it were a missing file, but named in a notice, and that
    /// a file dropped with it still opens.
    /// </summary>
    [TestMethod]
    public async Task OpenAsync_Folder_SaysItDoesNotOpen()
    {
        // Arrange (Given)
        DroppedFiles dropped = this.Create();

        // Act (When)
        await dropped.OpenAsync([new DocumentPath(@"C:\garden\beds"), new DocumentPath(@"C:\garden\plan.md")]);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { @"C:\garden\plan.md" },
            this._opened.ToArray(),
            "Only the file should open.");
        StringAssert.Contains(this._notice.Message, "it is a folder", "The notice should say why nothing opened.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates the class under test, recording what it opens.
    /// </summary>
    /// <returns>The instance.</returns>
    private DroppedFiles Create()
    {
        return new DroppedFiles(new RecordingPage(), this.RecordAsync, this._folders, this._notice);
    }

    /// <summary>
    /// Records a file opened.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>A completed task.</returns>
    private Task RecordAsync(DocumentPath path)
    {
        this._opened.Add(path.Value);
        return Task.CompletedTask;
    }

    #endregion Private Methods
}
