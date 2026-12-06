namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Linq;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the headings message <see cref="HostMessageWriter"/> writes, which the editor
/// offers while a link to a heading is typed.
/// </summary>
[TestClass]
public sealed class HostMessageWriterHeadingsTests
{
    /// <summary>
    /// The call every script makes, before its message.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a headings message carries its tab, and each heading's text and anchor in order.
    /// </summary>
    [TestMethod]
    public void Headings_Outline_CarriesTextAndAnchors()
    {
        // Arrange (Given)
        TabId tab = new TabId(new Guid("4f1c2b7e-9a0d-4c3e-8b5f-6a7d8e9f0a1b"));
        OutlineHeading[] headings = [Heading("Getting \"started\"", "getting-started"), Heading("Bulbs", "bulbs")];

        // Act (When)
        string script = HostMessageWriter.Headings(tab, headings);

        // Assert (Then)
        StringAssert.StartsWith(script, CallStart, "The script should only call the page's receiver.");
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - 2);
        using (JsonDocument message = JsonDocument.Parse(json))
        {
            JsonElement root = message.RootElement;
            Assert.AreEqual("headings", root.GetProperty("type").GetString(), "The message should be headings.");
            Assert.AreEqual(tab.ToString(), root.GetProperty("tabId").GetString(), "The message should name its tab.");
            CollectionAssert.AreEqual(
                new[] { "Getting \"started\"|getting-started", "Bulbs|bulbs" },
                root.GetProperty("headings").EnumerateArray().Select(Pair).ToArray(),
                "Each heading's text and anchor should arrive in document order.");
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes one heading of the message as its text and anchor, between a bar.
    /// </summary>
    /// <param name="item">The heading's object.</param>
    /// <returns>The pair.</returns>
    private static string Pair(JsonElement item)
    {
        return item.GetProperty("text").GetString() + "|" + item.GetProperty("anchor").GetString();
    }

    /// <summary>
    /// Makes a level-two heading at the start of the text.
    /// </summary>
    /// <param name="text">Its text.</param>
    /// <param name="anchor">Its anchor.</param>
    /// <returns>The heading.</returns>
    private static OutlineHeading Heading(string text, string anchor)
    {
        return new OutlineHeading
        {
            Level = new HeadingLevel(2),
            Text = new HeadingText(text),
            Anchor = new HeadingAnchor(anchor),
            Position = new SourceOffset(0),
        };
    }

    #endregion Private Methods
}
