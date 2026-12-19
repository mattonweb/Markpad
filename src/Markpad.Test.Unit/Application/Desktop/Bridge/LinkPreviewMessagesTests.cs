namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the two messages of a link's preview: the page's request, which
/// <see cref="PageMessageReader"/> reads, and the host's answer, which <see cref="HostMessageWriter"/> writes.
/// </summary>
[TestClass]
public sealed class LinkPreviewMessagesTests
{
    /// <summary>
    /// The call every script makes, before its message.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    /// <summary>
    /// An invented tab's identifier, as the page writes it.
    /// </summary>
    private const string TabHex = "4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a request for a preview is read with its tab, address and number.
    /// </summary>
    [TestMethod]
    public void Read_PreviewLink_ReadsTabAddressAndRequest()
    {
        // Arrange (Given)
        string body =
            "{\"type\":\"previewLink\",\"tabId\":\"" + TabHex + "\",\"href\":\"Seed%20list.md\",\"request\":4}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new LinkPreviewRequested
            {
                Tab = new TabId(new Guid(TabHex)),
                Address = new LinkAddress("Seed%20list.md"),
                Request = new PreviewRequest(4),
            },
            message,
            "The request should carry its tab, address and number.");
    }

    /// <summary>
    /// Unit test to verify that a request for a preview of a link inside a preview names the preview it is in.
    /// </summary>
    [TestMethod]
    public void Read_PreviewLinkInPreview_ReadsThePreview()
    {
        // Arrange (Given)
        string body =
            "{\"type\":\"previewLink\",\"tabId\":\"" + TabHex + "\",\"href\":\"Beds.md\",\"request\":5,\"preview\":4}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.AreEqual(
            new PreviewRequest(4),
            (message as LinkPreviewRequested)?.Preview,
            "The request should name the preview the link is in.");
    }

    /// <summary>
    /// Unit test to verify that the answer carries the request's number, the note's name, the anchor and the HTML, and
    /// that no preview is written as an empty body.
    /// </summary>
    [TestMethod]
    public void LinkPreview_PreviewOrNone_CarriesItsParts()
    {
        // Arrange (Given)
        LinkPreview preview = new LinkPreview
        {
            Title = "Seed list",
            Anchor = new HeadingAnchor("beans"),
            Body = new HtmlFragment("<h2 id=\"beans\">Beans</h2>"),
        };

        // Act (When)
        JsonElement shown = Message(HostMessageWriter.LinkPreview(new PreviewRequest(4), preview));
        JsonElement none = Message(HostMessageWriter.LinkPreview(new PreviewRequest(5), null));

        // Assert (Then)
        Assert.AreEqual("linkPreview", shown.GetProperty("type").GetString(), "The type should be linkPreview.");
        Assert.AreEqual(4, shown.GetProperty("request").GetInt32(), "The answer should carry the request's number.");
        Assert.AreEqual("Seed list", shown.GetProperty("title").GetString(), "The answer should name the note.");
        Assert.AreEqual("beans", shown.GetProperty("anchor").GetString(), "The answer should carry the anchor.");
        Assert.AreEqual(preview.Body.Value, shown.GetProperty("body").GetString(), "The HTML should arrive exactly.");
        Assert.AreEqual(string.Empty, none.GetProperty("body").GetString(), "No preview should be an empty body.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads the message a script delivers.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <returns>The message's root object.</returns>
    private static JsonElement Message(string script)
    {
        string json = script[CallStart.Length..^2];
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            return document.RootElement.Clone();
        }
    }

    #endregion Private Methods
}
