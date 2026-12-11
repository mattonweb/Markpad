namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="PageMessageReader"/> reads a diagram the user saves from the
/// viewer (PRD NAV-5).
/// </summary>
[TestClass]
public sealed class PageMessageReaderDiagramTests
{
    /// <summary>
    /// The tab every test here names.
    /// </summary>
    private const string Tab = "4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a diagram to save is read with its tab, its file type and its bytes.
    /// </summary>
    /// <param name="format">The file type as the page names it.</param>
    /// <param name="expected">The name of the file type read.</param>
    [TestMethod]
    [DataRow("png", "Png")]
    [DataRow("svg", "Svg")]
    public void Read_SaveDiagram_ReadsTabFormatAndContent(string format, string expected)
    {
        // Arrange (Given)
        string body = Body(format, Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47]));

        // Act (When)
        DiagramSaveRequested? message = PageMessageReader.Read(body) as DiagramSaveRequested;

        // Assert (Then)
        Assert.AreEqual(new TabId(new Guid(Tab)), message?.Tab, "The message should name the tab.");
        Assert.AreEqual(
            (DiagramFormat?)Enum.Parse<DiagramFormat>(expected),
            message?.Format,
            "The file type should be read.");
        CollectionAssert.AreEqual(
            new byte[] { 0x89, 0x50, 0x4E, 0x47 },
            message?.Content,
            "The file's bytes should be read from base64.");
    }

    /// <summary>
    /// Unit test to verify that a diagram the page could not draw is read with no bytes, so the host can say so.
    /// </summary>
    [TestMethod]
    public void Read_SaveDiagramWithNoData_HasNoContent()
    {
        // Arrange (Given)
        string body = Body("svg", string.Empty);

        // Act (When)
        DiagramSaveRequested? message = PageMessageReader.Read(body) as DiagramSaveRequested;

        // Assert (Then)
        Assert.IsNotNull(message, "The message should be read.");
        Assert.IsEmpty(message.Content, "A file the page could not make should have no bytes.");
    }

    /// <summary>
    /// Unit test to verify that a diagram to save is dropped when its file type is one the host does not save, or
    /// its bytes are not base64.
    /// </summary>
    /// <param name="format">The file type as the page names it.</param>
    /// <param name="data">The file's bytes as the page sent them.</param>
    [TestMethod]
    [DataRow("pdf", "iVBORw==")]
    [DataRow("png", "not base64!")]
    public void Read_SaveDiagramMalformed_IsNull(string format, string data)
    {
        // Arrange (Given)
        string body = Body(format, data);

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsNull(message, "A diagram the host cannot save should be dropped.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes a <c>saveDiagram</c> message for the tab every test here names.
    /// </summary>
    /// <param name="format">The file type.</param>
    /// <param name="data">The file's bytes as base64.</param>
    /// <returns>The message's JSON.</returns>
    private static string Body(string format, string data)
    {
        return $"{{\"type\":\"saveDiagram\",\"tabId\":\"{Tab}\",\"format\":\"{format}\",\"data\":\"{data}\"}}";
    }

    #endregion Private Methods
}
