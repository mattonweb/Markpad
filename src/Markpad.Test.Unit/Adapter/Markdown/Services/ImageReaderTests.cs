namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ImageReader"/> class, through the renderer that
/// issues its tokens.
/// </summary>
[TestClass]
public sealed class ImageReaderTests
{
    /// <summary>
    /// The adapter's services, over a fake file system holding an invented image and an invented text file.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The renderer that issues tokens.
    /// </summary>
    private IMarkdownRenderer? _renderer;

    /// <summary>
    /// The reader under test.
    /// </summary>
    private IImageReader? _reader;

    /// <summary>
    /// Registers the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        MockFileSystem fileSystem = MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>
        {
            [@"C:\garden\notes\images\raised-bed.png"] = MarkdownAdapterTestHost.PngBytes,
            [@"C:\garden\notes\images\other-bed.png"] = MarkdownAdapterTestHost.PngBytes,
            [@"C:\garden\notes\secrets.txt"] = Encoding.UTF8.GetBytes("Not an image."),
        });
        this._provider = MarkdownAdapterTestHost.CreateProvider(fileSystem);
        this._renderer = this._provider.GetRequiredService<IMarkdownRenderer>();
        this._reader = this._provider.GetRequiredService<IImageReader>();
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
    /// Unit test to verify that a token from the latest render opens its image, with the type read from its bytes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TokenFromLatestRender_OpensImage()
    {
        // Arrange (Given)
        ImageToken token = this.RenderToken("![Raised bed](images/raised-bed.png)");

        // Act (When)
        ImageContent? content = await this._reader!.OpenAsync(token);

        // Assert (Then)
        Assert.IsNotNull(
            content,
            "The image should open.");
        using (Stream stream = content.Content)
        using (MemoryStream copy = new MemoryStream())
        {
            await stream.CopyToAsync(copy);
            CollectionAssert.AreEqual(
                MarkdownAdapterTestHost.PngBytes,
                copy.ToArray(),
                "The bytes should be the file's, from the start.");
        }

        Assert.AreEqual(
            "image/png",
            content.ContentType.Value,
            "The type should come from the file's bytes.");
    }

    /// <summary>
    /// Unit test to verify that a token no render issued opens nothing (PRD IMG-7).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_UnknownToken_ReturnsNull()
    {
        // Arrange (Given)
        ImageToken token = new ImageToken("0123456789abcdef0123456789abcdef");

        // Act (When)
        ImageContent? content = await this._reader!.OpenAsync(token);

        // Assert (Then)
        Assert.IsNull(
            content,
            "An unknown token should open nothing.");
    }

    /// <summary>
    /// Unit test to verify that a file a document names as an image, but which is not one, is not handed over
    /// (PRD IMG-7).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_FileNotAnImage_ReturnsNull()
    {
        // Arrange (Given)
        ImageToken token = this.RenderToken("![notes](secrets.txt)");

        // Act (When)
        ImageContent? content = await this._reader!.OpenAsync(token);

        // Assert (Then)
        Assert.IsNull(
            content,
            "A file that is not an image should open nothing.");
    }

    /// <summary>
    /// Unit test to verify that the previous render's tokens still open, since the page may still show it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TokenFromPreviousRender_StillOpens()
    {
        // Arrange (Given)
        ImageToken token = this.RenderToken("![Raised bed](images/raised-bed.png)");
        this.RenderToken("![Other bed](images/other-bed.png)");

        // Act (When)
        ImageContent? content = await this._reader!.OpenAsync(token);

        // Assert (Then)
        Assert.IsNotNull(
            content,
            "The previous render's token should still open.");
        await content.Content.DisposeAsync();
    }

    /// <summary>
    /// Unit test to verify that a token from two renders ago no longer opens.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenAsync_TokenFromTwoRendersAgo_ReturnsNull()
    {
        // Arrange (Given)
        ImageToken token = this.RenderToken("![Raised bed](images/raised-bed.png)");
        this.RenderToken("![Other bed](images/other-bed.png)");
        this.RenderToken("No images now.");

        // Act (When)
        ImageContent? content = await this._reader!.OpenAsync(token);

        // Assert (Then)
        Assert.IsNull(
            content,
            "A token from two renders ago should open nothing.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Renders text as the invented garden-notes document and gives the first image's token.
    /// </summary>
    /// <param name="text">The Markdown.</param>
    /// <returns>The first image's token, or a token no file has when the text has no image.</returns>
    private ImageToken RenderToken(string text)
    {
        MarkdownSource source = new MarkdownSource(text);
        RenderedDocument document = this._renderer!.Render(
            source,
            MarkdownAdapterTestHost.Location,
            MarkdownAdapterTestHost.Options);
        if (document.Images.Length == 0)
        {
            return new ImageToken("ffffffffffffffffffffffffffffffff");
        }

        ImageResource image = document.Images[0];
        Assert.IsNotNull(
            image.Token,
            $"'{text}' should give its image a token.");
        return image.Token.Value;
    }

    #endregion Private Methods
}
