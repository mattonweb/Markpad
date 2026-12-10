namespace Markpad.Test.Unit.Application.Desktop.Pages;

using System;
using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="PageResourceServer"/> class, over the Markdown
/// adapter as the application registers it and the page files the build embeds.
/// </summary>
[TestClass]
public sealed class PageResourceServerTests
{
    /// <summary>
    /// The adapter's services, over a fake file system holding an invented image.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The server under test.
    /// </summary>
    private PageResourceServer? _server;

    /// <summary>
    /// Registers the adapter and builds the server before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        MockFileSystem fileSystem = MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>
        {
            [@"C:\garden\notes\images\raised-bed.png"] = MarkdownAdapterTestHost.PngBytes,
        });
        this._provider = MarkdownAdapterTestHost.CreateProvider(fileSystem);
        RenderResources renderResources = new RenderResources(
            this._provider.GetRequiredService<IRenderAssetReader>(),
            this._provider.GetRequiredService<IImageReader>());
        this._server = new PageResourceServer(new DocumentAssetReader(), renderResources);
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
    /// Unit test to verify that the page is served with the Content-Security-Policy that keeps document content from
    /// running script (PRD GFM-9).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RespondAsync_DocumentPage_IsPageWithPolicy()
    {
        // Arrange (Given)
        Uri address = PageAddresses.DocumentPage;

        // Act (When)
        PageResponse? response = await this._server!.RespondAsync(address);

        // Assert (Then)
        Assert.IsNotNull(
            response,
            "The page should be embedded; the build makes it from src/web/document.");
        await response.Content.DisposeAsync();
        Assert.AreEqual(
            PageResponseKind.Page,
            response.Kind,
            "The response should be the page.");
        StringAssert.Contains(
            PageResourceServer.HeadersFor(response),
            "Content-Security-Policy: default-src 'none'; script-src 'self';",
            "The page should allow scripts from its own origin only.");
    }

    /// <summary>
    /// Unit test to verify that the render package is served from under the app host.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RespondAsync_RenderScript_IsAsset()
    {
        // Arrange (Given)
        Uri address = new Uri("https://app.markpad/render/render.js");

        // Act (When)
        PageResponse? response = await this._server!.RespondAsync(address);

        // Assert (Then)
        Assert.IsNotNull(
            response,
            "render.js should be served.");
        await response.Content.DisposeAsync();
        Assert.AreEqual(
            "text/javascript; charset=utf-8",
            response.ContentType.Value,
            "render.js should be served as a script.");
    }

    /// <summary>
    /// Unit test to verify that an image from the latest render is served by its token, cached for good since its
    /// address changes with the file (PRD IMG-5).
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RespondAsync_ImageFromLatestRender_IsImage()
    {
        // Arrange (Given)
        RenderedDocument document = this._provider!.GetRequiredService<IMarkdownRenderer>().Render(
            new MarkdownSource("![Raised bed](images/raised-bed.png)"),
            MarkdownAdapterTestHost.Location,
            MarkdownAdapterTestHost.Options);
        Uri address = new Uri($"https://resource.markpad/{document.Images[0].Token?.Value}/raised-bed.png");

        // Act (When)
        PageResponse? response = await this._server!.RespondAsync(address);

        // Assert (Then)
        Assert.IsNotNull(
            response,
            "The image should be served.");
        await response.Content.DisposeAsync();
        Assert.AreEqual(
            PageResponseKind.Image,
            response.Kind,
            "The response should be an image.");
        StringAssert.Contains(
            PageResourceServer.HeadersFor(response),
            "immutable",
            "The image should be cached for good.");
        StringAssert.Contains(
            PageResourceServer.HeadersFor(response),
            "Access-Control-Allow-Origin: https://app.markpad",
            "The page should be able to read the image, to embed it in a rich-text copy.");
    }

    /// <summary>
    /// Unit test to verify that an address with nothing at it, on another scheme, port or host, or with a token no
    /// render issued, gets no answer.
    /// </summary>
    /// <param name="address">The requested address.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("https://app.markpad/missing.html")]
    [DataRow("https://app.markpad/Markpad.dll")]
    [DataRow("https://app.markpad/render/missing.js")]
    [DataRow("https://app.markpad/assets/")]
    [DataRow("https://app.markpad/.hidden.js")]
    [DataRow("http://app.markpad/document.html")]
    [DataRow("https://app.markpad:8443/document.html")]
    [DataRow("https://example.com/document.html")]
    [DataRow("https://resource.markpad/not-a-token/raised-bed.png")]
    [DataRow("https://resource.markpad/0123456789abcdef0123456789abcdef/raised-bed.png")]
    public async Task RespondAsync_NothingThere_ReturnsNull(string address)
    {
        // Arrange (Given)
        Uri requested = new Uri(address);

        // Act (When)
        PageResponse? response = await this._server!.RespondAsync(requested);

        // Assert (Then)
        Assert.IsNull(
            response,
            $"'{address}' should get no answer.");
    }

    #endregion Public Methods
}
