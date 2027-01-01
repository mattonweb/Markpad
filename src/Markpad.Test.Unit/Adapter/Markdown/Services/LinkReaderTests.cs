namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="LinkReader"/> class.
/// </summary>
[TestClass]
public sealed class LinkReaderTests
{
    /// <summary>
    /// Parses the HTML the reader reads.
    /// </summary>
    private readonly HtmlBodySanitizer _sanitizer = new HtmlBodySanitizer();

    /// <summary>
    /// The reader under test, over a fake file system holding an invented guide and photo.
    /// </summary>
    private LinkReader? _reader;

    /// <summary>
    /// Creates the reader before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        MockFileSystem fileSystem = MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>
        {
            [@"C:\garden\notes\guide.md"] = [],
            [@"C:\garden\notes\photo.jpg"] = [],
            [@"C:\garden\notes\beds.markdown"] = [],
            [@"C:\garden\notes\beds.mdown"] = [],
            [@"C:\garden\notes\beds.MKD"] = [],
        });
        this._reader = new LinkReader(fileSystem);
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that each kind of link resolves to what clicking it should do (PRD NAV-3).
    /// </summary>
    /// <param name="href">The link's address.</param>
    /// <param name="kind">The expected kind.</param>
    [TestMethod]
    [DataRow("#section-two", LinkKind.Anchor)]
    [DataRow("https://example.com/seeds", LinkKind.Web)]
    [DataRow("mailto:club@example.com", LinkKind.Web)]
    [DataRow("guide.md", LinkKind.Document)]
    [DataRow("guide.md#planting", LinkKind.Document)]
    [DataRow("beds.markdown", LinkKind.Document)]
    [DataRow("beds.mdown", LinkKind.Document)]
    [DataRow("beds.MKD#roses", LinkKind.Document)]
    [DataRow("photo.jpg", LinkKind.File)]
    [DataRow("missing.md", LinkKind.Unresolved)]
    public void Read_Link_ResolvesToItsKind(string href, LinkKind kind)
    {
        // Arrange (Given)
        string html = $"<a href=\"{href}\">link</a>";

        // Act (When)
        DocumentLink[] links = this.Read(html, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.HasCount(
            1,
            links,
            "One link should be read.");
        Assert.AreEqual(
            href,
            links[0].Address.Value,
            "The address should be as the HTML carries it.");
        Assert.AreEqual(
            kind,
            links[0].Kind,
            $"'{href}' should be {kind}.");
    }

    /// <summary>
    /// Unit test to verify that a document link names the file to open.
    /// </summary>
    [TestMethod]
    public void Read_DocumentLink_NamesTheFile()
    {
        // Arrange (Given)
        string html = "<a href=\"guide.md\">guide</a>";

        // Act (When)
        DocumentLink[] links = this.Read(html, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.AreEqual(
            @"C:\garden\notes\guide.md",
            links[0].Path?.Value,
            "The link should name the guide.");
    }

    /// <summary>
    /// Unit test to verify that a document link keeps the heading its address names, percent-decoded, and that one
    /// naming none has no anchor.
    /// </summary>
    /// <param name="href">The link's address.</param>
    /// <param name="anchor">The expected anchor, or <see langword="null"/>.</param>
    [TestMethod]
    [DataRow("guide.md#sowing-%C3%A9t%C3%A9", "sowing-été")]
    [DataRow("guide.md#", null)]
    [DataRow("guide.md", null)]
    public void Read_DocumentLink_KeepsTheHeadingItNames(string href, string? anchor)
    {
        // Arrange (Given)
        string html = $"<a href=\"{href}\">guide</a>";

        // Act (When)
        DocumentLink[] links = this.Read(html, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.AreEqual(
            anchor,
            links[0].Anchor?.Value,
            $"'{href}' should name the heading '{anchor}'.");
    }

    /// <summary>
    /// Unit test to verify that an address linked twice is listed once.
    /// </summary>
    [TestMethod]
    public void Read_RepeatedAddress_ListsItOnce()
    {
        // Arrange (Given)
        string html = "<a href=\"guide.md\">guide</a> and <a href=\"guide.md\">again</a>";

        // Act (When)
        DocumentLink[] links = this.Read(html, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.HasCount(
            1,
            links,
            "A repeated address should be listed once.");
    }

    /// <summary>
    /// Unit test to verify that a relative link in a document not yet saved is unresolved.
    /// </summary>
    [TestMethod]
    public void Read_NoLocation_RelativeLinkIsUnresolved()
    {
        // Arrange (Given)
        string html = "<a href=\"guide.md\">guide</a>";

        // Act (When)
        DocumentLink[] links = this.Read(html, null);

        // Assert (Then)
        Assert.AreEqual(
            LinkKind.Unresolved,
            links[0].Kind,
            "A relative link should be unresolved without a location.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Parses HTML and reads its links.
    /// </summary>
    /// <param name="html">The HTML.</param>
    /// <param name="location">The document's location.</param>
    /// <returns>The links.</returns>
    private DocumentLink[] Read(string html, DocumentLocation? location)
    {
        using (IHtmlDocument document = this._sanitizer.Parse(html))
        {
            return this._reader!.Read(document, location);
        }
    }

    #endregion Private Methods
}
