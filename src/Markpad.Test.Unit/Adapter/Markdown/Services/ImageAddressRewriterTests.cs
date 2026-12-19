namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ImageAddressRewriter"/> class.
/// </summary>
[TestClass]
public sealed class ImageAddressRewriterTests
{
    /// <summary>
    /// The invented image beside the invented document.
    /// </summary>
    private const string BedImagePath = @"C:\garden\notes\images\raised-bed.png";

    /// <summary>
    /// An invented image in another folder, named by drive path.
    /// </summary>
    private const string PictureImagePath = @"C:\pictures\bed.png";

    /// <summary>
    /// Parses and writes the HTML around the rewriter.
    /// </summary>
    private readonly HtmlBodySanitizer _sanitizer = new HtmlBodySanitizer();

    /// <summary>
    /// The fake file system holding the two images.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The rewriter under test.
    /// </summary>
    private ImageAddressRewriter? _rewriter;

    /// <summary>
    /// Creates the rewriter over a fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>
        {
            [BedImagePath] = MarkdownAdapterTestHost.PngBytes,
            [PictureImagePath] = MarkdownAdapterTestHost.PngBytes,
        });
        this._rewriter = new ImageAddressRewriter(
            this._fileSystem,
            new WikiLinkResolver(
                new VaultRoots(this._fileSystem, TimeProvider.System),
                new VaultIndex(this._fileSystem, TimeProvider.System),
                this._fileSystem));
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a found image's address becomes the image host, its token and its file name, loaded
    /// lazily, and that the result names the token and the file.
    /// </summary>
    [TestMethod]
    public void Rewrite_FoundImage_PointsAtTokenAddress()
    {
        // Arrange (Given)
        string html = "<img src=\"images/raised-bed.png\" alt=\"Raised bed\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        ImageResource image = images[0];
        Assert.AreEqual(
            ImageStatus.Found,
            image.Status,
            "The image should be found.");
        Assert.AreEqual(
            BedImagePath,
            image.Path?.Value,
            "The result should name the file.");
        StringAssert.Contains(
            written,
            $"src=\"https://resource.markpad/{image.Token?.Value}/raised-bed.png\"",
            "The address should be the image host, the token and the file name.");
        StringAssert.Contains(
            written,
            "loading=\"lazy\"",
            "The image should load as it nears the screen.");
    }

    /// <summary>
    /// Unit test to verify that an image named twice gets one token, so the browser loads it once.
    /// </summary>
    [TestMethod]
    public void Rewrite_SameFileTwice_GivesOneToken()
    {
        // Arrange (Given)
        string html = "<img src=\"images/raised-bed.png\"><img src=\"./images/raised-bed.png\">";

        // Act (When)
        (_, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            images[0].Token,
            images[1].Token,
            "Both references to one file should share a token.");
    }

    /// <summary>
    /// Unit test to verify that changing an image file gives it a new token, so the browser cannot show the old copy
    /// from its cache (PRD IMG-5).
    /// </summary>
    [TestMethod]
    public void Rewrite_ChangedFile_GivesNewToken()
    {
        // Arrange (Given)
        string html = "<img src=\"images/raised-bed.png\">";
        (_, ImageResource[] before) = this.Rewrite(html, MarkdownAdapterTestHost.Options);
        this._fileSystem!.File.SetLastWriteTimeUtc(BedImagePath, MarkdownAdapterTestHost.FileTime.AddMinutes(1));

        // Act (When)
        (_, ImageResource[] after) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreNotEqual(
            before[0].Token,
            after[0].Token,
            "A changed file should get a new token.");
    }

    /// <summary>
    /// Unit test to verify that an image whose file does not exist becomes a placeholder naming the path as written,
    /// decoded (PRD IMG-4).
    /// </summary>
    [TestMethod]
    public void Rewrite_MissingFile_ShowsPlaceholderNamingPath()
    {
        // Arrange (Given)
        string html = "<img src=\"images/missing%20bed.png\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Missing,
            images[0].Status,
            "The image should be missing.");
        Assert.AreEqual(
            "<span class=\"markdown-image-missing\">Image not found: images/missing bed.png</span>",
            written,
            "The image should become a placeholder naming its path.");
    }

    /// <summary>
    /// Unit test to verify that a remote image keeps its address while remote images are on.
    /// </summary>
    [TestMethod]
    public void Rewrite_RemoteImageAllowed_KeepsAddress()
    {
        // Arrange (Given)
        string html = "<img src=\"https://example.com/seed-packet.png\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Remote,
            images[0].Status,
            "The image should be remote.");
        Assert.AreEqual(
            html,
            written,
            "The remote image should keep its address.");
    }

    /// <summary>
    /// Unit test to verify that a remote image is blocked while remote images are off (PRD GFM-11).
    /// </summary>
    [TestMethod]
    public void Rewrite_RemoteImageNotAllowed_IsBlocked()
    {
        // Arrange (Given)
        string html = "<img src=\"https://example.com/seed-packet.png\">";
        RenderOptions options = new RenderOptions
        {
            AllowRemoteImages = false,
            ImageBaseAddress = MarkdownAdapterTestHost.Options.ImageBaseAddress,
        };

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Blocked,
            images[0].Status,
            "The image should be blocked.");
        StringAssert.Contains(
            written,
            "Image blocked: https://example.com/seed-packet.png",
            "The placeholder should name the blocked address.");
    }

    /// <summary>
    /// Unit test to verify that a document cannot name a token address itself, even with remote images on: neither
    /// on the image host, nor in the <c>markpad:</c> scheme Linux serves images from, which the sanitizer keeps.
    /// </summary>
    /// <param name="address">The address the document writes.</param>
    [TestMethod]
    [DataRow("https://resource.markpad/0123456789abcdef0123456789abcdef/bed.png")]
    [DataRow("markpad://resource/0123456789abcdef0123456789abcdef/bed.png")]
    public void Rewrite_AddressOnImageHost_IsBlocked(string address)
    {
        // Arrange (Given)
        string html = $"<img src=\"{address}\">";

        // Act (When)
        (_, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Blocked,
            images[0].Status,
            "An address on the image host should be blocked.");
    }

    /// <summary>
    /// Unit test to verify that an image in raw HTML named by drive path is found, like a Markdown image (PRD IMG-1).
    /// </summary>
    [TestMethod]
    public void Rewrite_RawHtmlDrivePath_IsFound()
    {
        // Arrange (Given)
        string html = $"<img src=\"{PictureImagePath}\" width=\"300\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Found,
            images[0].Status,
            "The drive path should be found.");
        StringAssert.Contains(
            written,
            "width=\"300\"",
            "The size hint should stay (PRD IMG-6).");
    }

    /// <summary>
    /// Unit test to verify that a script address is blocked rather than left for the sanitizer.
    /// </summary>
    [TestMethod]
    public void Rewrite_ScriptAddress_IsBlocked()
    {
        // Arrange (Given)
        string html = "<img src=\"javascript:alert(1)\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Blocked,
            images[0].Status,
            "A script address should be blocked.");
        Assert.DoesNotContain(
            "<img",
            written,
            "The image element should be gone.");
    }

    /// <summary>
    /// Unit test to verify that each address in a <c>picture</c>'s source set becomes a token address with its
    /// descriptor, as the image's <c>src</c> does, and that the result names every one.
    /// </summary>
    [TestMethod]
    public void Rewrite_PictureSourceSet_PointsEachAtTokenAddress()
    {
        // Arrange (Given)
        string html = "<picture><source srcset=\"images/raised-bed.png 800w, " + PictureImagePath + " 1600w\">"
            + "<img src=\"images/raised-bed.png\"></picture>";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        string expected = $"srcset=\"https://resource.markpad/{images[0].Token?.Value}/raised-bed.png 800w, "
            + $"https://resource.markpad/{images[1].Token?.Value}/bed.png 1600w\"";
        Assert.HasCount(
            3,
            images,
            "The result should name both candidates and the image.");
        Assert.IsTrue(
            Array.TrueForAll(images, static image => image.Status == ImageStatus.Found),
            "Every address should be found.");
        StringAssert.Contains(
            written,
            expected,
            "Each candidate should become its token address and keep its descriptor.");
    }

    /// <summary>
    /// Unit test to verify that a candidate whose file does not exist is dropped from the source set, with no
    /// placeholder, while the image itself shows.
    /// </summary>
    [TestMethod]
    public void Rewrite_SourceSetMissingFile_DropsCandidate()
    {
        // Arrange (Given)
        string html = "<img src=\"images/raised-bed.png\" srcset=\"images/missing-bed.png 2x\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Missing,
            images[1].Status,
            "The candidate should be missing.");
        Assert.AreEqual(
            $"<img src=\"https://resource.markpad/{images[0].Token?.Value}/raised-bed.png\" loading=\"lazy\">",
            written,
            "The source set should go, and the image should show.");
    }

    /// <summary>
    /// Unit test to verify that a <c>picture</c>'s source with no candidate left is removed, so the browser falls
    /// back to the image.
    /// </summary>
    [TestMethod]
    public void Rewrite_SourceWithNoCandidateLeft_IsRemoved()
    {
        // Arrange (Given)
        string html = "<picture><source srcset=\"https://example.com/bed.webp\"><img src=\"images/raised-bed.png\">"
            + "</picture>";
        RenderOptions options = new RenderOptions
        {
            AllowRemoteImages = false,
            ImageBaseAddress = MarkdownAdapterTestHost.Options.ImageBaseAddress,
        };

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, options);

        // Assert (Then)
        Assert.AreEqual(
            ImageStatus.Blocked,
            images[0].Status,
            "The remote candidate should be blocked.");
        Assert.DoesNotContain(
            "<source",
            written,
            "The source should be gone.");
    }

    /// <summary>
    /// Unit test to verify that an image with a source set and no <c>src</c> is not a missing image: its candidates
    /// are rewritten and it is given no <c>src</c>.
    /// </summary>
    [TestMethod]
    public void Rewrite_SourceSetWithoutSource_KeepsImage()
    {
        // Arrange (Given)
        string html = "<img srcset=\"images/raised-bed.png 1x\">";

        // Act (When)
        (string written, ImageResource[] images) = this.Rewrite(html, MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.HasCount(
            1,
            images,
            "The result should name the one candidate.");
        Assert.AreEqual(
            $"<img srcset=\"https://resource.markpad/{images[0].Token?.Value}/raised-bed.png 1x\">",
            written,
            "The image should keep its rewritten source set and no src.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Parses HTML, rewrites its images as the invented garden-notes document, and writes it back out.
    /// </summary>
    /// <param name="html">The HTML.</param>
    /// <param name="options">The render's options.</param>
    /// <returns>The rewritten HTML and the images.</returns>
    private (string Written, ImageResource[] Images) Rewrite(string html, RenderOptions options)
    {
        using (IHtmlDocument document = this._sanitizer.Parse(html))
        {
            ImageResource[] images = this._rewriter!.Rewrite(document, MarkdownAdapterTestHost.Location, options);
            HtmlFragment written = this._sanitizer.Write(document);
            return (written.Value, images);
        }
    }

    #endregion Private Methods
}
