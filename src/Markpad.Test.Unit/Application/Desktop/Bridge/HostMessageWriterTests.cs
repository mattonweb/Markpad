namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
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
    /// Unit test to verify that a preferences message carries the editor settings the page applies.
    /// </summary>
    [TestMethod]
    public void Preferences_Message_CarriesTheEditorSettings()
    {
        // Arrange (Given)
        AppSettings defaults = AppSettings.Default;
        AppSettings settings = new AppSettings
        {
            OpenMode = defaults.OpenMode,
            NewTabMode = defaults.NewTabMode,
            RestoreSession = defaults.RestoreSession,
            Theme = defaults.Theme,
            AllowRemoteImages = defaults.AllowRemoteImages,
            AttachmentFolder = defaults.AttachmentFolder,
            EditorFontFamily = new EditorFontFamily("'Cascadia Code', monospace"),
            EditorFontSize = new EditorFontSize(16),
            LineNumbers = false,
            WordWrap = false,
            PreviewSizeThreshold = defaults.PreviewSizeThreshold,
            CheckForUpdates = defaults.CheckForUpdates,
        };

        // Act (When)
        string script = HostMessageWriter.Preferences(settings);

        // Assert (Then)
        Assert.AreEqual(
            "preferences",
            ReadMember(script, "type"),
            "The type should be preferences.");
        Assert.AreEqual(
            "false",
            ReadMember(script, "lineNumbers"),
            "Line numbers should be off.");
        Assert.AreEqual(
            "false",
            ReadMember(script, "wordWrap"),
            "Wrapping should be off.");
        Assert.AreEqual(
            "'Cascadia Code', monospace",
            ReadMember(script, "fontFamily"),
            "The font list should arrive as written.");
        Assert.AreEqual(
            "16",
            ReadMember(script, "fontSize"),
            "The font size should be 16.");
    }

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
    [DataRow("LivePreview", "livePreview")]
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
    /// Unit test to verify that a Live Preview map carries its version and covered range, and each entry as the short
    /// array the page reads.
    /// </summary>
    [TestMethod]
    public void LivePreviewMap_EachEntryKind_IsItsShortArray()
    {
        // Arrange (Given)
        LivePreviewMap map = new LivePreviewMap
        {
            Outcome = RenderOutcome.Rendered,
            Covered = Range(0, 40),
            Entries =
            [
                new LivePreviewStyle { Range = Range(0, 8), Kind = LivePreviewStyleKind.Heading2 },
                new LivePreviewHidden { Range = Range(0, 3) },
                new LivePreviewStyle
                {
                    Range = Range(10, 15),
                    Kind = LivePreviewStyleKind.Link,
                    Address = new LinkAddress("guide.md"),
                },
                new LivePreviewBullet { Range = Range(18, 19) },
                new LivePreviewTask { Range = Range(20, 23), IsChecked = true },
                new LivePreviewWidget
                {
                    Range = Range(25, 40),
                    Html = new HtmlFragment("<hr>"),
                    Placement = WidgetPlacement.Block,
                    Images = [],
                    Links = [],
                },
            ],
            Outline = [],
            Links = [],
            Images = [],
        };

        // Act (When)
        string script = HostMessageWriter.LivePreviewMap(Tab, new TextVersion(7), map);

        // Assert (Then)
        Assert.AreEqual(
            "livePreviewMap",
            ReadMember(script, "type"),
            "The type should be livePreviewMap.");
        Assert.AreEqual(
            "7 0 40",
            ReadMember(script, "version") + " " + ReadMember(script, "from") + " " + ReadMember(script, "to"),
            "The map should carry its version and the range it covers.");
        Assert.AreEqual(
            "[[\"s\",0,8,\"h2\"],[\"h\",0,3],[\"s\",10,15,\"link\",\"guide.md\"],[\"m\",18,19],[\"t\",20,23,1],"
                + "[\"w\",25,40,\"\\u003Chr\\u003E\",1]]",
            ReadMember(script, "entries"),
            "Each entry should be its short array.");
    }

    /// <summary>
    /// Unit test to verify that the Obsidian styles reach the page under the names its style sheet uses, a callout's
    /// name carrying its kind and a wikilink's entry carrying its address (PRD OBS-1, OBS-4, OBS-8).
    /// </summary>
    [TestMethod]
    public void LivePreviewMap_ObsidianStyles_NamesEachStyle()
    {
        // Arrange (Given)
        LivePreviewMap map = new LivePreviewMap
        {
            Outcome = RenderOutcome.Rendered,
            Covered = Range(0, 40),
            Entries =
            [
                new LivePreviewStyle
                {
                    Range = Range(0, 20),
                    Kind = LivePreviewStyleKind.Callout,
                    Callout = CalloutKind.Question,
                },
                new LivePreviewStyle { Range = Range(10, 15), Kind = LivePreviewStyleKind.CalloutTitle },
                new LivePreviewStyle
                {
                    Range = Range(22, 26),
                    Kind = LivePreviewStyleKind.WikiLink,
                    Address = new LinkAddress("Seed%20list.md"),
                },
                new LivePreviewStyle
                {
                    Range = Range(28, 32),
                    Kind = LivePreviewStyleKind.UnresolvedLink,
                    Address = new LinkAddress("Plans"),
                },
                new LivePreviewStyle { Range = Range(34, 40), Kind = LivePreviewStyleKind.Tag },
            ],
            Outline = [],
            Links = [],
            Images = [],
        };

        // Act (When)
        string script = HostMessageWriter.LivePreviewMap(Tab, new TextVersion(7), map);

        // Assert (Then)
        Assert.AreEqual(
            "[[\"s\",0,20,\"callout-question\"],[\"s\",10,15,\"callout-title\"],"
                + "[\"s\",22,26,\"wikilink\",\"Seed%20list.md\"],[\"s\",28,32,\"unresolved\",\"Plans\"],"
                + "[\"s\",34,40,\"tag\"]]",
            ReadMember(script, "entries"),
            "Each Obsidian style should reach the page under its own name.");
    }

    /// <summary>
    /// Unit test to verify that inserted text reaches the page as written, quotes and line breaks included.
    /// </summary>
    [TestMethod]
    public void InsertText_Link_CarriesTextAsWritten()
    {
        // Arrange (Given)
        string text = "![\"plan\"](assets/plan.png)</script>\n";

        // Act (When)
        string script = HostMessageWriter.InsertText(Tab, text);

        // Assert (Then)
        Assert.AreEqual(
            "insertText",
            ReadMember(script, "type"),
            "The type should be insertText.");
        Assert.AreEqual(
            text,
            ReadMember(script, "text"),
            "The text should arrive unchanged.");
        Assert.AreEqual(
            "false",
            ReadMember(script, "blocks"),
            "The text should go in at the cursor as it is.");
    }

    /// <summary>
    /// Unit test to verify that inserted blocks reach the page marked as blocks, so it puts them on lines of their own.
    /// </summary>
    [TestMethod]
    public void InsertBlocks_List_MarksTextAsBlocks()
    {
        // Arrange (Given)
        string text = "- Beans\n- Peas";

        // Act (When)
        string script = HostMessageWriter.InsertBlocks(Tab, text);

        // Assert (Then)
        Assert.AreEqual(
            "true",
            ReadMember(script, "blocks"),
            "The text should be marked as blocks.");
    }

    /// <summary>
    /// Unit test to verify that a print message carries the document's title and HTML as written.
    /// </summary>
    [TestMethod]
    public void Print_Document_CarriesTitleAndBody()
    {
        // Arrange (Given)
        HtmlFragment body = new HtmlFragment("<h1 id=\"sowing\">Sowing</h1></script>");

        // Act (When)
        string script = HostMessageWriter.Print("Garden \"plan\"", body);

        // Assert (Then)
        Assert.AreEqual(
            "print",
            ReadMember(script, "type"),
            "The type should be print.");
        Assert.AreEqual(
            "Garden \"plan\"",
            ReadMember(script, "title"),
            "The title should arrive unchanged.");
        Assert.AreEqual(
            body.Value,
            ReadMember(script, "body"),
            "The HTML should arrive unchanged.");
    }

    /// <summary>
    /// Unit test to verify that a plain-text print message carries the document's title and its text as written,
    /// markup included, for the page to set as text.
    /// </summary>
    [TestMethod]
    public void PrintText_Document_CarriesTitleAndText()
    {
        // Arrange (Given)
        string text = "Sow <b>beans</b> in May.\r\n\tWater \"daily\".</script>";

        // Act (When)
        string script = HostMessageWriter.PrintText("seeds.txt", text);

        // Assert (Then)
        Assert.AreEqual(
            "printText",
            ReadMember(script, "type"),
            "The type should be printText.");
        Assert.AreEqual(
            "seeds.txt",
            ReadMember(script, "title"),
            "The title should be the file's whole name.");
        Assert.AreEqual(
            text,
            ReadMember(script, "text"),
            "The text should arrive unchanged.");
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
    /// Makes a source range.
    /// </summary>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <returns>The range.</returns>
    private static SourceRange Range(int from, int to)
    {
        return new SourceRange(new SourceOffset(from), new SourceOffset(to));
    }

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
