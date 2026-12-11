namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="PageMessageReader"/> class.
/// </summary>
[TestClass]
public sealed class PageMessageReaderTests
{
    /// <summary>
    /// The tab every message here is for, as the page writes it: 32 hexadecimal digits.
    /// </summary>
    private const string TabHex = "4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b";

    /// <summary>
    /// The same tab, as the host reads it.
    /// </summary>
    private static readonly TabId Tab = new TabId(new Guid(TabHex));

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
    /// Unit test to verify that the page's answer to a print message is read.
    /// </summary>
    [TestMethod]
    public void Read_PrintReady_IsPrintReady()
    {
        // Arrange (Given)
        string body = "{\"type\":\"printReady\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsInstanceOfType<PrintReady>(
            message,
            "The message should be the print copy's readiness.");
    }

    /// <summary>
    /// Unit test to verify that a rich-text copy is read with its HTML, its text and whether it is the whole document.
    /// </summary>
    [TestMethod]
    public void Read_RichText_ReadsHtmlTextAndWhole()
    {
        // Arrange (Given)
        string body = "{\"type\":\"richText\",\"html\":\"<p style=\\\"color: #1f2328\\\">Sow</p>\","
            + "\"text\":\"Sow\",\"document\":true}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new RichTextCopied { Html = "<p style=\"color: #1f2328\">Sow</p>", Text = "Sow", IsDocument = true },
            message,
            "The message should be the copy.");
    }

    /// <summary>
    /// Unit test to verify that a rich-text copy that does not say whether it is the whole document is dropped.
    /// </summary>
    [TestMethod]
    public void Read_RichTextWithoutDocument_IsDropped()
    {
        // Arrange (Given)
        string body = "{\"type\":\"richText\",\"html\":\"<p>Sow</p>\",\"text\":\"Sow\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsNull(message, "A malformed message should be dropped.");
    }

    /// <summary>
    /// Unit test to verify that the page's request to map now is read with its tab.
    /// </summary>
    [TestMethod]
    public void Read_MapNow_ReadsTab()
    {
        // Arrange (Given)
        string body = "{\"type\":\"mapNow\",\"tabId\":\"" + TabHex + "\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new MapRequested { Tab = Tab },
            message,
            "The message should ask to map the tab now.");
    }

    /// <summary>
    /// Unit test to verify that the kind of line the cursor is on is read as the command that makes it.
    /// </summary>
    /// <param name="heading">The heading level the page sends, 0 for a line that is not a heading.</param>
    /// <param name="expected">The name of the command expected.</param>
    [TestMethod]
    [DataRow(0, "Paragraph")]
    [DataRow(1, "Heading1")]
    [DataRow(4, "Heading4")]
    [DataRow(6, "Heading6")]
    public void Read_Block_ReadsFormat(int heading, string expected)
    {
        // Arrange (Given)
        string body = "{\"type\":\"block\",\"tabId\":\"" + TabHex + "\",\"heading\":" + heading + ",\"formats\":[]}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new BlockReported { Tab = Tab, Format = Enum.Parse<FormatCommand>(expected), Formats = ActiveFormats.None },
            message,
            "The message should name the tab and the kind of line.");
    }

    /// <summary>
    /// Unit test to verify that the formats the cursor is in are read by name, and a name the host does not know is
    /// left out.
    /// </summary>
    [TestMethod]
    public void Read_BlockFormats_ReadsKnownFormats()
    {
        // Arrange (Given)
        string body = "{\"type\":\"block\",\"tabId\":\"" + TabHex
            + "\",\"heading\":0,\"formats\":[\"bold\",\"quote\",\"sparkle\"]}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            ActiveFormats.Bold | ActiveFormats.Quote,
            (message as BlockReported)?.Formats,
            "Bold and quote should be read, and the unknown name left out.");
    }

    /// <summary>
    /// Unit test to verify that the status bar's report is read with the cursor and the word counts, and with no
    /// selected count when the page sends none.
    /// </summary>
    /// <param name="selected">The selected word count the page sends, as JSON.</param>
    /// <param name="expected">The selected word count expected, or <see langword="null"/> for none.</param>
    [TestMethod]
    [DataRow("null", null)]
    [DataRow("12", 12)]
    public void Read_Selection_ReadsCursorAndCounts(string selected, int? expected)
    {
        // Arrange (Given)
        string body = "{\"type\":\"selection\",\"tabId\":\"" + TabHex
            + "\",\"line\":3,\"column\":7,\"words\":245,\"selectedWords\":" + selected + "}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        StatusReported want = new StatusReported
        {
            Tab = Tab,
            Cursor = new CursorPlace(3, 7),
            Words = new WordCount(245),
            SelectedWords = expected is { } count ? new WordCount(count) : null,
        };
        Assert.AreEqual(want, message, "The message should name the tab, the cursor and the counts.");
    }

    /// <summary>
    /// Unit test to verify that a report with a line before the first is dropped.
    /// </summary>
    [TestMethod]
    public void Read_SelectionAtLineZero_IsNull()
    {
        // Arrange (Given)
        string body = "{\"type\":\"selection\",\"tabId\":\"" + TabHex
            + "\",\"line\":0,\"column\":1,\"words\":0,\"selectedWords\":null}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsNull(message, "A line of 0 should make the message unreadable.");
    }

    /// <summary>
    /// Unit test to verify that a paste is read with its tab, its HTML and its plain text.
    /// </summary>
    [TestMethod]
    public void Read_Paste_ReadsHtmlAndText()
    {
        // Arrange (Given)
        string body = "{\"type\":\"paste\",\"tabId\":\"" + TabHex
            + "\",\"html\":\"<b>Beans</b>\",\"text\":\"Beans\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new HtmlPasted { Tab = Tab, Html = new PastedHtml("<b>Beans</b>"), Text = "Beans" },
            message,
            "The message should name the tab and carry the paste's HTML and text.");
    }

    /// <summary>
    /// Unit test to verify that a pasted or dropped image is read with its tab, its name and its decoded bytes.
    /// </summary>
    /// <param name="name">The name field's JSON.</param>
    /// <param name="expected">The file name expected.</param>
    [TestMethod]
    [DataRow("null", null)]
    [DataRow("\"beds.png\"", "beds.png")]
    public void Read_ImageInserted_ReadsNameAndBytes(string name, string? expected)
    {
        // Arrange (Given)
        string body = "{\"type\":\"imageInserted\",\"tabId\":\"" + TabHex + "\",\"name\":" + name
            + ",\"contentType\":\"image/png\",\"data\":\"iVBORw==\"}";

        // Act (When)
        ImageInserted? message = PageMessageReader.Read(body) as ImageInserted;

        // Assert (Then)
        Assert.AreEqual(
            Tab,
            message?.Tab,
            "The message should name the tab.");
        Assert.AreEqual(
            expected,
            message?.FileName,
            "A pasted image has no name; a dropped one keeps its own.");
        CollectionAssert.AreEqual(
            new byte[] { 0x89, 0x50, 0x4E, 0x47 },
            message?.Content,
            "The bytes should be decoded from base64.");
    }

    /// <summary>
    /// Unit test to verify that a link click is read with its tab and address.
    /// </summary>
    [TestMethod]
    public void Read_LinkActivated_ReadsTabAndAddress()
    {
        // Arrange (Given)
        string body = "{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\",\"href\":\"guide.md\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new LinkActivated { Tab = Tab, Address = new LinkAddress("guide.md") },
            message,
            "The link click should carry its tab and address.");
    }

    /// <summary>
    /// Unit test to verify that a click on a link in a preview is read with the request the preview answered.
    /// </summary>
    [TestMethod]
    public void Read_LinkActivatedInPreview_ReadsThePreview()
    {
        // Arrange (Given)
        string body = "{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\",\"href\":\"guide.md\",\"preview\":4}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new LinkActivated { Tab = Tab, Address = new LinkAddress("guide.md"), Preview = new PreviewRequest(4) },
            message,
            "A link in a preview should carry the request the preview answered.");
    }

    /// <summary>
    /// Unit test to verify that the blocks in view are read as source offsets.
    /// </summary>
    [TestMethod]
    public void Read_VisibleRange_ReadsOffsets()
    {
        // Arrange (Given)
        string body = "{\"type\":\"visibleRange\",\"tabId\":\"" + TabHex + "\",\"from\":40,\"to\":120}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new VisibleRange { Tab = Tab, From = new SourceOffset(40), To = new SourceOffset(120) },
            message,
            "The range should carry its tab and offsets.");
    }

    /// <summary>
    /// Unit test to verify that each shortcut the page forwards is read as its command.
    /// </summary>
    /// <param name="name">The command's name, as the page writes it.</param>
    /// <param name="expected">The command's name in the host.</param>
    [TestMethod]
    [DataRow("open", "Open")]
    [DataRow("save", "Save")]
    [DataRow("saveAs", "SaveAs")]
    [DataRow("newTab", "NewTab")]
    [DataRow("closeTab", "CloseTab")]
    [DataRow("nextTab", "NextTab")]
    [DataRow("previousTab", "PreviousTab")]
    [DataRow("toggleMode", "ToggleMode")]
    [DataRow("toggleSource", "ToggleSource")]
    [DataRow("print", "Print")]
    public void Read_Shortcut_IsItsCommand(string name, string expected)
    {
        // Arrange (Given)
        string body = "{\"type\":\"shortcut\",\"command\":\"" + name + "\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new ShortcutPressed { Command = Enum.Parse<ShortcutCommand>(expected) },
            message,
            $"'{name}' should be {expected}.");
    }

    /// <summary>
    /// Unit test to verify that a batch of edits is read with its base version and each change in order.
    /// </summary>
    [TestMethod]
    public void Read_Changes_ReadsBaseVersionAndChanges()
    {
        // Arrange (Given)
        string body = "{\"type\":\"changes\",\"tabId\":\"" + TabHex + "\",\"baseVersion\":3,\"version\":4,"
            + "\"changes\":[{\"from\":0,\"to\":0,\"insert\":\"# \"},{\"from\":10,\"to\":14,\"insert\":\"\"}]}";

        // Act (When)
        EditsSent? edits = PageMessageReader.Read(body) as EditsSent;

        // Assert (Then)
        Assert.IsNotNull(
            edits,
            "The message should be a batch of edits.");
        Assert.AreEqual(
            new TextVersion(3),
            edits.BaseVersion,
            "The base version should be 3.");
        Assert.HasCount(
            2,
            edits.Changes.Changes,
            "Both changes should be read.");
        Assert.AreEqual(
            new TextChange { From = new TextPosition(10), To = new TextPosition(14), Inserted = SessionText.Empty },
            edits.Changes.Changes[1],
            "The second change should delete four characters.");
    }

    /// <summary>
    /// Unit test to verify that the page's answer to a flush is read with its version, or none when the page held no
    /// edits for the tab.
    /// </summary>
    /// <param name="version">The version the page wrote.</param>
    /// <param name="expected">The version read, or -1 for none.</param>
    [TestMethod]
    [DataRow(6, 6)]
    [DataRow(-1, -1)]
    public void Read_Flushed_ReadsVersion(int version, int expected)
    {
        // Arrange (Given)
        string body = "{\"type\":\"flushed\",\"tabId\":\"" + TabHex + "\",\"version\":" + version + "}";

        // Act (When)
        Flushed? flushed = PageMessageReader.Read(body) as Flushed;

        // Assert (Then)
        Assert.IsNotNull(
            flushed,
            "The message should be a flush answer.");
        Assert.AreEqual(
            expected,
            flushed.Version?.Value ?? -1,
            $"The version should be {expected}.");
    }

    /// <summary>
    /// Unit test to verify that a tab's view state is read with its cursor and scroll position.
    /// </summary>
    [TestMethod]
    public void Read_ViewState_ReadsCursorAndScrollTop()
    {
        // Arrange (Given)
        string body = "{\"type\":\"viewState\",\"tabId\":\"" + TabHex + "\",\"cursor\":52,\"scrollTop\":40}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new ViewStateReported { Tab = Tab, Cursor = new TextPosition(52), ScrollTop = new TextPosition(40) },
            message,
            "The view state should carry its tab, cursor and scroll position.");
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
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\",\"href\":null}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":1,\"href\":\"guide.md\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\",\"href\":\"guide.md\",\"preview\":\"4\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"" + TabHex + "\",\"href\":\"guide.md\",\"preview\":-1}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"1\",\"href\":\"guide.md\"}")]
    [DataRow("{\"type\":\"linkActivated\",\"tabId\":\"00000000000000000000000000000000\",\"href\":\"guide.md\"}")]
    [DataRow("{\"type\":\"visibleRange\",\"tabId\":\"" + TabHex + "\",\"from\":-1,\"to\":3}")]
    [DataRow("{\"type\":\"visibleRange\",\"tabId\":\"" + TabHex + "\",\"from\":1.5,\"to\":3}")]
    [DataRow("{\"type\":\"shortcut\",\"command\":\"reload\"}")]
    [DataRow("{\"type\":\"changes\",\"tabId\":\"" + TabHex + "\",\"baseVersion\":3,\"version\":5,\"changes\":[]}")]
    [DataRow("{\"type\":\"changes\",\"tabId\":\"" + TabHex + "\",\"baseVersion\":3,\"version\":4,"
        + "\"changes\":[{\"from\":4,\"to\":2,\"insert\":\"\"}]}")]
    [DataRow("{\"type\":\"viewState\",\"tabId\":\"" + TabHex + "\",\"cursor\":-3,\"scrollTop\":0}")]
    [DataRow("{\"type\":\"mapNow\"}")]
    [DataRow("{\"type\":\"block\",\"tabId\":\"" + TabHex + "\",\"heading\":7}")]
    [DataRow("{\"type\":\"block\",\"tabId\":\"" + TabHex + "\",\"heading\":-1}")]
    [DataRow("{\"type\":\"block\",\"tabId\":\"" + TabHex + "\"}")]
    [DataRow("{\"type\":\"imageInserted\",\"tabId\":\"" + TabHex + "\",\"name\":null,\"data\":\"not base64\"}")]
    [DataRow("{\"type\":\"imageInserted\",\"tabId\":\"" + TabHex + "\",\"name\":null}")]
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
