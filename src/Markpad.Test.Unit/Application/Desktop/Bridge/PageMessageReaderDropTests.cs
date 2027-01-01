namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="PageMessageReader"/> reads files dropped on the page, with the
/// paths WebView2 gives beside the message.
/// </summary>
[TestClass]
public sealed class PageMessageReaderDropTests
{
    /// <summary>
    /// The drop message, for the tab every test here uses.
    /// </summary>
    private const string Body = "{\"type\":\"filesDropped\",\"tabId\":\"4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b\"}";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a drop is read with its tab and each file's path, in order.
    /// </summary>
    [TestMethod]
    public void ReadDropped_WithPaths_ReadsTabAndFiles()
    {
        // Arrange (Given)
        string[] paths = [@"C:\garden\notes\train-photo.jpg", @"C:\downloads\sowing.pdf"];

        // Act (When)
        FilesDropped? message = PageMessageReader.ReadDropped(Body, paths) as FilesDropped;

        // Assert (Then)
        Assert.AreEqual(
            new TabId(new Guid("4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b")),
            message?.Tab,
            "The message should name the tab.");
        CollectionAssert.AreEqual(
            paths,
            message?.Files.Select(file => file.Value).ToArray(),
            "Every dropped file's path should be read, in order.");
    }

    /// <summary>
    /// Unit test to verify that files dropped on a tab shown to read are read as files to open.
    /// </summary>
    [TestMethod]
    public void ReadDropped_OpenFiles_ReadsTheFilesToOpen()
    {
        // Arrange (Given)
        string[] paths = [@"C:\garden\plan.md", @"C:\garden\beds.mkd"];

        // Act (When)
        FilesOpened? message = PageMessageReader.ReadDropped("{\"type\":\"openFiles\"}", paths) as FilesOpened;

        // Assert (Then)
        CollectionAssert.AreEqual(
            paths,
            message?.Files.Select(file => file.Value).ToArray(),
            "Every dropped file's path should be read, in order.");
    }

    /// <summary>
    /// Unit test to verify that a drop is dropped when it comes with no files, a path that is not a full one, a
    /// message of another type, or malformed JSON.
    /// </summary>
    /// <param name="body">The message.</param>
    /// <param name="path">The one path given beside it, or <see langword="null"/> for none.</param>
    [TestMethod]
    [DataRow(Body, null)]
    [DataRow(Body, @"notes\plan.md")]
    [DataRow("{\"type\":\"ready\",\"tabId\":\"4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b\"}", @"C:\garden\plan.md")]
    [DataRow("{\"type\":\"filesDropped\"", @"C:\garden\plan.md")]
    public void ReadDropped_Malformed_IsNull(string body, string? path)
    {
        // Arrange (Given)
        string[] paths = path is null ? [] : [path];

        // Act (When)
        PageMessage? message = PageMessageReader.ReadDropped(body, paths);

        // Assert (Then)
        Assert.IsNull(message, "A drop the host cannot use should be dropped.");
    }

    #endregion Public Methods
}
