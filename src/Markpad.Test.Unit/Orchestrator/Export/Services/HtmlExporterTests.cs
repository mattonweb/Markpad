namespace Markpad.Test.Unit.Orchestrator.Export.Services;

using System;
using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Export.Contracts;
using Markpad.Orchestrator.Export.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="HtmlExporter"/> class, through the orchestrator's
/// registration over the real adapters (PRD EXP-1 to EXP-3).
/// </summary>
[TestClass]
public sealed class HtmlExporterTests
{
    /// <summary>
    /// A second invented image, with different bytes from the first but the same file name.
    /// </summary>
    private static readonly byte[] OtherPngBytes = MarkdownAdapterTestHost.PngBytes.Append((byte)0x2A).ToArray();

    /// <summary>
    /// The fake file system, holding two invented images that share a name: one in the note's folder and one in a
    /// sibling folder.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The orchestrator's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The exporter under test.
    /// </summary>
    private IHtmlExporter? _exporter;

    /// <summary>
    /// Registers the orchestrator over the fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>
        {
            [@"C:\garden\notes\images\raised-bed.png"] = MarkdownAdapterTestHost.PngBytes,
            [@"C:\garden\shared\raised-bed.png"] = OtherPngBytes,
        });
        this._provider = ExportTestHost.CreateProvider(this._fileSystem);
        this._exporter = this._provider.GetRequiredService<IHtmlExporter>();
    }

    /// <summary>
    /// Disposes the orchestrator's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that the single file embeds images from the document's folder and a sibling folder, and
    /// points nothing at the render's image host (PRD EXP-1, EXP-2).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_SingleFileWithLocalImages_EmbedsEachImage()
    {
        // Arrange (Given)
        const string Markdown = "![Raised bed](images/raised-bed.png)\n\n![Shared bed](../shared/raised-bed.png)\n";

        // Act (When)
        ExportOutcome outcome = await this.ExportAsync(Markdown, ExportForm.SingleFile);

        // Assert (Then)
        string html = this.ReadTarget();
        Assert.AreEqual(
            ExportStatus.Exported,
            outcome.Status,
            "The export should be written.");
        Assert.AreEqual(
            2,
            outcome.ImagesIncluded,
            "Both images should be included.");
        Assert.AreEqual(
            2,
            Regex.Count(html, "src=\"data:image/png;base64,"),
            "Each image should be embedded.");
        Assert.DoesNotContain(
            ImageLinks.Base.Host,
            html,
            "No address should point at the render's image host.");
        Assert.IsFalse(
            this._fileSystem!.Directory.Exists(@"C:\garden\export\plan_files"),
            "The single file should write no folder.");
    }

    /// <summary>
    /// Unit test to verify that the folder form copies two different images that share a name to two files, and
    /// points the HTML at each copy (PRD EXP-2).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_FolderWithSameNamedImages_CopiesEachWithoutCollision()
    {
        // Arrange (Given)
        const string Markdown = "![Raised bed](images/raised-bed.png)\n\n![Shared bed](../shared/raised-bed.png)\n";
        const string Images = @"C:\garden\export\plan_files\images\";

        // Act (When)
        ExportOutcome outcome = await this.ExportAsync(Markdown, ExportForm.FileAndFolder);

        // Assert (Then)
        string html = this.ReadTarget();
        Assert.AreEqual(
            2,
            outcome.ImagesIncluded,
            "Both images should be included.");
        CollectionAssert.AreEqual(
            MarkdownAdapterTestHost.PngBytes,
            await this._fileSystem!.File.ReadAllBytesAsync(Images + "raised-bed.png"),
            "The first image should be copied under its own name.");
        CollectionAssert.AreEqual(
            OtherPngBytes,
            await this._fileSystem.File.ReadAllBytesAsync(Images + "raised-bed-2.png"),
            "The second image should be copied under a numbered name.");
        StringAssert.Contains(
            html,
            "src=\"plan_files/images/raised-bed.png\"",
            "The HTML should point at the first copy.");
        StringAssert.Contains(
            html,
            "src=\"plan_files/images/raised-bed-2.png\"",
            "The HTML should point at the second copy.");
    }

    /// <summary>
    /// Unit test to verify that the folder form copies each size a <c>picture</c>'s source set names, and points each
    /// candidate at its copy with its descriptor and the comma between them kept.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_FolderWithPictureSourceSet_CopiesEachSize()
    {
        // Arrange (Given)
        const string Markdown = "<picture>\n"
            + "  <source srcset=\"images/raised-bed.png 800w, ../shared/raised-bed.png 1600w\">\n"
            + "  <img src=\"images/raised-bed.png\" alt=\"Raised bed\">\n"
            + "</picture>\n";

        // Act (When)
        ExportOutcome outcome = await this.ExportAsync(Markdown, ExportForm.FileAndFolder);

        // Assert (Then)
        string html = this.ReadTarget();
        Assert.AreEqual(
            2,
            outcome.ImagesIncluded,
            "Both sizes should be included.");
        StringAssert.Contains(
            html,
            "srcset=\"plan_files/images/raised-bed.png 800w, plan_files/images/raised-bed-2.png 1600w\"",
            "The source set should point at each copy.");
        StringAssert.Contains(
            html,
            "src=\"plan_files/images/raised-bed.png\"",
            "The image should point at its copy.");
    }

    /// <summary>
    /// Unit test to verify that an image shown twice is copied once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_FolderWithImageShownTwice_CopiesItOnce()
    {
        // Arrange (Given)
        const string Markdown = "![Bed](images/raised-bed.png) and again ![Bed](images/raised-bed.png)\n";

        // Act (When)
        ExportOutcome outcome = await this.ExportAsync(Markdown, ExportForm.FileAndFolder);

        // Assert (Then)
        Assert.AreEqual(
            1,
            outcome.ImagesIncluded,
            "The image should be counted once.");
        Assert.HasCount(
            1,
            this._fileSystem!.Directory.GetFiles(@"C:\garden\export\plan_files\images"),
            "The image should be copied once.");
        Assert.AreEqual(
            2,
            Regex.Count(this.ReadTarget(), "src=\"plan_files/images/raised-bed.png\""),
            "Both images should point at the copy.");
    }

    /// <summary>
    /// Unit test to verify that an image on the web stays a link and a missing image is counted (PRD EXP-2).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_RemoteAndMissingImages_KeepsLinkAndCountsMissing()
    {
        // Arrange (Given)
        const string Markdown = "![Seeds](https://example.com/seed-packet.png)\n\n![Gone](images/compost.png)\n";

        // Act (When)
        ExportOutcome outcome = await this.ExportAsync(Markdown, ExportForm.SingleFile);

        // Assert (Then)
        string html = this.ReadTarget();
        StringAssert.Contains(
            html,
            "src=\"https://example.com/seed-packet.png\"",
            "The image on the web should stay a link.");
        Assert.AreEqual(
            1,
            outcome.ImagesMissing,
            "The missing image should be counted.");
        StringAssert.Contains(
            html,
            "Image not found: images/compost.png",
            "The missing image should show its note, as on screen.");
    }

    /// <summary>
    /// Unit test to verify that a document with no math, code or diagrams carries no script and no font.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_PlainDocument_CarriesNoScriptsOrFonts()
    {
        // Arrange (Given)
        const string Markdown = "# Spring planting\n\nSow the *peas* after the last frost.\n";

        // Act (When)
        await this.ExportAsync(Markdown, ExportForm.SingleFile);

        // Assert (Then)
        string html = this.ReadTarget();
        Assert.DoesNotContain(
            "<script",
            html,
            "A plain document should need no script.");
        Assert.DoesNotContain(
            "@font-face",
            html,
            "A plain document should need no font.");
        StringAssert.Contains(
            html,
            "<title>Spring planting</title>",
            "The title should be the first top-level heading.");
    }

    /// <summary>
    /// Unit test to verify that a document with math embeds the text script once and only the WOFF2 fonts, and that
    /// the embedded script cannot end its element early.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_SingleFileWithMath_EmbedsTextScriptAndWoff2Fonts()
    {
        // Arrange (Given)
        const string Markdown = "Area of a round bed: $A = \\pi r^2$.\n";

        // Act (When)
        await this.ExportAsync(Markdown, ExportForm.SingleFile);

        // Assert (Then)
        string html = this.ReadTarget();
        Assert.AreEqual(
            1,
            Regex.Count(html, "<script>"),
            "The text script should be embedded once.");
        Assert.AreEqual(
            1,
            Regex.Count(html, "</script", RegexOptions.IgnoreCase),
            "Only the element's own end tag should close a script.");
        Assert.AreEqual(
            20,
            Regex.Count(html, "url\\(data:font/woff2;base64,"),
            "Each of KaTeX's fonts should be embedded once, as WOFF2.");
        Assert.DoesNotContain(
            "format(\"truetype\")",
            html,
            "No other font format should remain.");
    }

    /// <summary>
    /// Unit test to verify that the folder form copies the diagram script and links it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_FolderWithDiagram_CopiesDiagramScript()
    {
        // Arrange (Given)
        const string Markdown = "```mermaid\ngraph TD\n  Seed --> Sprout\n```\n";

        // Act (When)
        await this.ExportAsync(Markdown, ExportForm.FileAndFolder);

        // Assert (Then)
        StringAssert.Contains(
            this.ReadTarget(),
            "<script src=\"plan_files/export-diagrams.js\"></script>",
            "The HTML should run the copied diagram script.");
        Assert.IsTrue(
            this._fileSystem!.File.Exists(@"C:\garden\export\plan_files\export-diagrams.js"),
            "The diagram script should be copied.");
    }

    /// <summary>
    /// Unit test to verify that an export never overwrites the document's own file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_TargetIsSource_RefusesAndWritesNothing()
    {
        // Arrange (Given)
        ExportRequest request = new ExportRequest
        {
            Text = new SessionText("# Plan\n"),
            Source = ExportTestHost.Source,
            Target = new DocumentPath(@"C:\GARDEN\notes\plan.md"),
            Form = ExportForm.SingleFile,
            AllowRemoteImages = true,
        };

        // Act (When)
        ExportOutcome outcome = await this._exporter!.ExportAsync(request);

        // Assert (Then)
        Assert.AreEqual(
            ExportStatus.SameAsSource,
            outcome.Status,
            "The export should be refused.");
        Assert.IsFalse(
            this._fileSystem!.File.Exists(ExportTestHost.Source.Value),
            "Nothing should be written.");
    }

    /// <summary>
    /// Unit test to verify that a document with no top-level heading takes its file's name as the title.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ExportAsync_NoTopLevelHeading_TitleIsFileName()
    {
        // Arrange (Given)
        const string Markdown = "## Beds\n\nThree raised beds.\n";

        // Act (When)
        await this.ExportAsync(Markdown, ExportForm.SingleFile);

        // Assert (Then)
        StringAssert.Contains(
            this.ReadTarget(),
            "<title>plan</title>",
            "The title should be the document's file name.");
    }

    /// <summary>
    /// Unit test to verify that the export assembly references no user-interface assembly, so a command line or
    /// another program can call it (PRD EXP-3).
    /// </summary>
    [TestMethod]
    public void ExportAssembly_References_NoUserInterfaceAssembly()
    {
        // Arrange (Given)
        string[] forbidden = ["Avalonia", "Markpad.Application", "Microsoft.Web.WebView2"];

        // Act (When)
        string[] referenced = typeof(IHtmlExporter).Assembly.GetReferencedAssemblies()
            .Select(static name => name.Name ?? string.Empty)
            .ToArray();

        // Assert (Then)
        Assert.IsFalse(
            referenced.Any(name => forbidden.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))),
            "The export should reference no user-interface assembly: " + string.Join(", ", referenced));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Exports the invented note.
    /// </summary>
    /// <param name="markdown">The note's text.</param>
    /// <param name="form">The export's form.</param>
    /// <returns>How the export went.</returns>
    private Task<ExportOutcome> ExportAsync(string markdown, ExportForm form)
    {
        ExportRequest request = new ExportRequest
        {
            Text = new SessionText(markdown),
            Source = ExportTestHost.Source,
            Target = ExportTestHost.Target,
            Form = form,
            AllowRemoteImages = true,
        };
        return this._exporter!.ExportAsync(request);
    }

    /// <summary>
    /// Reads the exported HTML file.
    /// </summary>
    /// <returns>The file's text.</returns>
    private string ReadTarget()
    {
        return this._fileSystem!.File.ReadAllText(ExportTestHost.Target.Value);
    }

    #endregion Private Methods
}
