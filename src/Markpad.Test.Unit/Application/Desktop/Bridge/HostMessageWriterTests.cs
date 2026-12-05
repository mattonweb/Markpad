namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;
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

    /// <summary>
    /// An invented note, with the line breaks a load message has to carry.
    /// </summary>
    private const string SeedPlan = "# Seed plan\n\nSow the beans in May.\n";

    /// <summary>
    /// The tab every message here is for.
    /// </summary>
    private static readonly TabId Tab = new TabId(new Guid("4f1c2b7e-9a0d-4c3e-8b5f-6a7d8e9f0a1b"));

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
        string script = HostMessageWriter.Rendered(Tab, new DocumentVersion(3), new HtmlFragment(html));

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
        string script = HostMessageWriter.Rendered(Tab, new DocumentVersion(7), body);

        // Assert (Then)
        Assert.AreEqual(
            "rendered",
            ReadMember(script, "type"),
            "The type should be rendered.");
        Assert.AreEqual(
            "4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b",
            ReadMember(script, "tabId"),
            "The tab should be written as 32 hexadecimal digits.");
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
        string script = HostMessageWriter.Reveal(Tab, position);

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

    /// <summary>
    /// Unit test to verify that a load message carries the tab's text, version, mode and view state.
    /// </summary>
    [TestMethod]
    public void Load_SourceTab_CarriesTextVersionModeAndView()
    {
        // Arrange (Given)
        TabSnapshot tab = new TabSnapshot
        {
            Id = Tab,
            Text = new SessionText(SeedPlan),
            Version = new TextVersion(4),
            Mode = TabMode.Source,
            Cursor = new TextPosition(13),
            ScrollTop = new TextPosition(0),
            Modified = true,
            ReadOnly = false,
            Disk = DiskState.Current,
        };

        // Act (When)
        string script = HostMessageWriter.Load(tab, PageMode.Source);

        // Assert (Then)
        Assert.AreEqual(
            "load",
            ReadMember(script, "type"),
            "The type should be load.");
        Assert.AreEqual(
            SeedPlan,
            ReadMember(script, "text"),
            "The page should receive the text exactly.");
        Assert.AreEqual(
            "4",
            ReadMember(script, "version"),
            "The version should be 4.");
        Assert.AreEqual(
            "source",
            ReadMember(script, "mode"),
            "The mode should be source.");
        Assert.AreEqual(
            "13",
            ReadMember(script, "cursor"),
            "The cursor should be 13.");
    }

    /// <summary>
    /// Unit test to verify that each page mode is written by the name the page reads.
    /// </summary>
    /// <param name="mode">The page mode's name in the host.</param>
    /// <param name="expected">The name the page reads.</param>
    [TestMethod]
    [DataRow("Read", "read")]
    [DataRow("Source", "source")]
    [DataRow("PlainText", "plainText")]
    public void Select_Mode_WritesThePagesName(string mode, string expected)
    {
        // Arrange (Given)
        TabId tab = Tab;

        // Act (When)
        string script = HostMessageWriter.Select(tab, Enum.Parse<PageMode>(mode));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            ReadMember(script, "mode"),
            $"{mode} should be written as {expected}.");
    }

    /// <summary>
    /// Unit test to verify that close and flush messages carry only their type and tab.
    /// </summary>
    [TestMethod]
    public void CloseAndFlush_Message_CarryTypeAndTab()
    {
        // Arrange (Given)
        TabId tab = Tab;

        // Act (When)
        string close = HostMessageWriter.Close(tab);
        string flush = HostMessageWriter.Flush(tab);

        // Assert (Then)
        Assert.AreEqual(
            "close",
            ReadMember(close, "type"),
            "The first type should be close.");
        Assert.AreEqual(
            "flush",
            ReadMember(flush, "type"),
            "The second type should be flush.");
        Assert.AreEqual(
            tab.ToString(),
            ReadMember(flush, "tabId"),
            "The flush should name the tab.");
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
