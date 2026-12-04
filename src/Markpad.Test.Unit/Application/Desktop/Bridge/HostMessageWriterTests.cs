namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="HostMessageWriter"/> class.
/// </summary>
[TestClass]
public sealed class HostMessageWriterTests
{
    /// <summary>
    /// What every script starts with: the call to the page's receiver.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    /// <summary>
    /// What every script ends with.
    /// </summary>
    private const string CallEnd = ");";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that document text cannot end the call early and become script: every character that
    /// could is escaped, and the page still receives the text exactly.
    /// </summary>
    [TestMethod]
    public void Rendered_HostileBody_StaysInsideTheCall()
    {
        // Arrange (Given)
        string html = "<p>\"});alert(1);//</p></script><script>alert(2)</script>\u2028\u2029'`${x}";

        // Act (When)
        string script = HostMessageWriter.Rendered(new TabId(1), new DocumentVersion(3), new HtmlFragment(html));

        // Assert (Then)
        StringAssert.StartsWith(
            script,
            CallStart,
            "The script should only call the page's receiver.");
        StringAssert.EndsWith(
            script,
            CallEnd,
            "The script should only call the page's receiver.");
        Assert.DoesNotContain(
            "</script>",
            script,
            "No closing script tag should appear unescaped.");
        Assert.AreEqual(
            html,
            ReadMember(script, "body"),
            "The page should receive the body exactly.");
    }

    /// <summary>
    /// Unit test to verify that a rendered message carries its type, tab and version.
    /// </summary>
    [TestMethod]
    public void Rendered_Message_CarriesTypeTabAndVersion()
    {
        // Arrange (Given)
        HtmlFragment body = new HtmlFragment("<p>Plant the beans.</p>");

        // Act (When)
        string script = HostMessageWriter.Rendered(new TabId(2), new DocumentVersion(7), body);

        // Assert (Then)
        Assert.AreEqual(
            "rendered",
            ReadMember(script, "type"),
            "The type should be rendered.");
        Assert.AreEqual(
            "2",
            ReadMember(script, "tabId"),
            "The tab should be 2.");
        Assert.AreEqual(
            "7",
            ReadMember(script, "version"),
            "The version should be 7.");
    }

    /// <summary>
    /// Unit test to verify that a reveal message carries the source offset to scroll to.
    /// </summary>
    [TestMethod]
    public void Reveal_Message_CarriesPosition()
    {
        // Arrange (Given)
        SourceOffset position = new SourceOffset(212);

        // Act (When)
        string script = HostMessageWriter.Reveal(new TabId(1), position);

        // Assert (Then)
        Assert.AreEqual(
            "reveal",
            ReadMember(script, "type"),
            "The type should be reveal.");
        Assert.AreEqual(
            "212",
            ReadMember(script, "position"),
            "The position should be 212.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads one member of the message a script delivers.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <param name="name">The member's name.</param>
    /// <returns>The member's value, as text.</returns>
    private static string ReadMember(string script, string name)
    {
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - CallEnd.Length);
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            JsonElement member = document.RootElement.GetProperty(name);
            return member.ValueKind == JsonValueKind.String ? member.GetString() ?? string.Empty : member.GetRawText();
        }
    }

    #endregion Private Methods
}
