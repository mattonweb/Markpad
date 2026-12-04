namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="PageMessageReader"/> class.
/// </summary>
[TestClass]
public sealed class PageMessageReaderTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the page's ready message is read.
    /// </summary>
    [TestMethod]
    public void Read_Ready_IsPageReady()
    {
        // Arrange (Given)
        string body = "{\"type\":\"ready\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsInstanceOfType<PageReady>(
            message,
            "The message should be ready.");
    }

    /// <summary>
    /// Unit test to verify that a link click is read with its tab and address.
    /// </summary>
    [TestMethod]
    public void Read_LinkActivated_ReadsTabAndAddress()
    {
        // Arrange (Given)
        string body = "{\"type\":\"linkActivated\",\"tabId\":1,\"href\":\"guide.md\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new LinkActivated { Tab = new TabId(1), Address = new LinkAddress("guide.md") },
            message,
            "The link click should carry its tab and address.");
    }

    /// <summary>
    /// Unit test to verify that the blocks in view are read as source offsets.
    /// </summary>
    [TestMethod]
    public void Read_VisibleRange_ReadsOffsets()
    {
        // Arrange (Given)
        string body = "{\"type\":\"visibleRange\",\"tabId\":1,\"from\":40,\"to\":120}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new VisibleRange { Tab = new TabId(1), From = new SourceOffset(40), To = new SourceOffset(120) },
            message,
            "The range should carry its tab and offsets.");
    }

    /// <summary>
    /// Unit test to verify that Ctrl+O pressed in the page is read as the Open command.
    /// </summary>
    [TestMethod]
    public void Read_ShortcutOpen_IsOpen()
    {
        // Arrange (Given)
        string body = "{\"type\":\"shortcut\",\"command\":\"open\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new ShortcutPressed { Command = ShortcutCommand.Open },
            message,
            "The shortcut should be Open.");
    }

    /// <summary>
    /// Unit test to verify that a malformed message, or one the host does not take, is dropped rather than trusted.
    /// </summary>
    /// <param name="body">The message's JSON.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("not json")]
    [DataRow("[]")]
    [DataRow("{}")]
    [DataRow("{\"type\":\"unknown\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":1}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":1,\"href\":null}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":0,\"href\":\"guide.md\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"1\",\"href\":\"guide.md\"}")]
    [DataRow("{\"type\":\"visibleRange\",\"tabId\":1,\"from\":-1,\"to\":3}")]
    [DataRow("{\"type\":\"visibleRange\",\"tabId\":1,\"from\":1.5,\"to\":3}")]
    [DataRow("{\"type\":\"shortcut\",\"command\":\"save\"}")]
    public void Read_Malformed_ReturnsNull(string body)
    {
        // Arrange (Given)
        string json = body;

        // Act (When)
        PageMessage? message = PageMessageReader.Read(json);

        // Assert (Then)
        Assert.IsNull(
            message,
            $"'{body}' should be dropped.");
    }

    #endregion Public Methods
}
