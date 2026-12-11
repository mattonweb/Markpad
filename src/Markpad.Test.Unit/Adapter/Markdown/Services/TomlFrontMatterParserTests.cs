namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.Collections.Generic;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Parsers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="TomlFrontMatterParser"/> class, through the
/// renderer that uses it.
/// </summary>
[TestClass]
public sealed class TomlFrontMatterParserTests
{
    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// Registers the adapter before each test, as the application does.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = MarkdownAdapterTestHost.CreateProvider(MarkdownAdapterTestHost.CreateGarden());
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that front matter between <c>+++</c> lines gives properties and is not shown as text,
    /// whatever line endings the document uses and with spaces after a fence.
    /// </summary>
    /// <param name="text">The document.</param>
    [TestMethod]
    [DataRow("+++\ntitle = \"Beds\"\n+++\nBody\n")]
    [DataRow("+++\r\ntitle = \"Beds\"\r\n+++\r\nBody\r\n")]
    [DataRow("+++  \ntitle = \"Beds\"\n+++ \nBody")]
    public void Render_FrontMatter_ReturnsPropertiesAndHidesTheToml(string text)
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(text);

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.HasCount(
            1,
            document.Properties,
            "The front matter's one key should be a property.");
        Assert.AreEqual(
            "Beds",
            document.Properties[0].Values[0].Value,
            "The property should hold the string's value.");
        Assert.DoesNotContain(
            "title =",
            document.Body.Value,
            "The TOML should not be shown as text.");
        StringAssert.Contains(
            document.Body.Value,
            "<p data-source-from=",
            "The body should follow the front matter.");
    }

    /// <summary>
    /// Unit test to verify that <c>+++</c> is front matter only on the document's first line and only when a later
    /// line closes it; otherwise it stays text, as Markdig leaves YAML's <c>---</c>.
    /// </summary>
    /// <param name="text">The document.</param>
    /// <param name="shown">Text the body should still show.</param>
    [TestMethod]
    [DataRow("+++\ntitle = \"Beds\"\n", "title = ")]
    [DataRow("\n+++\ntitle = \"Beds\"\n+++\n", "title = ")]
    [DataRow("Intro\n\n+++\ntitle = \"Beds\"\n+++\n", "title = ")]
    [DataRow("+++ draft\ntitle = \"Beds\"\n+++\n", "+++ draft")]
    public void Render_FenceNotAtTheTopOrUnclosed_LeavesItAsText(string text, string shown)
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(text);

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.IsEmpty(
            document.Properties,
            "There should be no properties.");
        Assert.Contains(
            shown,
            document.Body.Value,
            "The text should still be shown.");
    }

    /// <summary>
    /// Unit test to verify that embedding a note leaves out its TOML front matter, as it does YAML front matter.
    /// </summary>
    [TestMethod]
    public void Render_EmbeddedNoteWithFrontMatter_LeavesItOut()
    {
        // Arrange (Given)
        this._provider?.Dispose();
        this._provider = MarkdownAdapterTestHost.CreateProvider(MarkdownAdapterTestHost.CreateFileSystem(
            new Dictionary<string, byte[]>
            {
                [@"C:\garden\.obsidian\app.json"] = Encoding.UTF8.GetBytes("{}"),
                [@"C:\garden\notes\Bean post.md"] = Encoding.UTF8.GetBytes(
                    "+++\nseason = \"spring\"\n+++\nSow the beans.\n"),
            }));
        MarkdownSource source = new MarkdownSource("![[Bean post]]\n");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.Contains(
            "Sow the beans.",
            document.Body.Value,
            "The note's body should be embedded.");
        Assert.DoesNotContain(
            "season",
            document.Body.Value,
            "The note's front matter should be left out.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Renders a document as the application does.
    /// </summary>
    /// <param name="source">The Markdown.</param>
    /// <returns>The rendered document.</returns>
    private RenderedDocument Render(MarkdownSource source)
    {
        return this._provider!.GetRequiredService<IMarkdownRenderer>()
            .Render(source, MarkdownAdapterTestHost.Location, MarkdownAdapterTestHost.Options);
    }

    #endregion Private Methods
}
