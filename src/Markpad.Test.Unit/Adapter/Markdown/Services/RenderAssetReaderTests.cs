namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.Collections.Generic;
using System.IO;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="RenderAssetReader"/> class, through the adapter's
/// registration. The files come from the render package the build embeds.
/// </summary>
[TestClass]
public sealed class RenderAssetReaderTests
{
    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The reader under test.
    /// </summary>
    private IRenderAssetReader? _reader;

    /// <summary>
    /// Registers the adapter before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = MarkdownAdapterTestHost.CreateProvider(
            MarkdownAdapterTestHost.CreateFileSystem(new Dictionary<string, byte[]>()));
        this._reader = this._provider.GetRequiredService<IRenderAssetReader>();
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
    /// Unit test to verify that the package's entry files open with the content type the browser needs.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <param name="expected">The expected content type.</param>
    [TestMethod]
    [DataRow("render.js", "text/javascript; charset=utf-8")]
    [DataRow("render.css", "text/css; charset=utf-8")]
    public void Open_EntryFile_OpensWithContentType(string path, string expected)
    {
        // Arrange (Given)
        AssetPath asset = new AssetPath(path);

        // Act (When)
        RenderAsset? opened = this._reader!.Open(asset);

        // Assert (Then)
        Assert.IsNotNull(
            opened,
            $"'{path}' should be embedded; the build makes it from src/web/render.");
        using (Stream content = opened.Content)
        {
            Assert.IsGreaterThan(
                0L,
                content.Length,
                $"'{path}' should not be empty.");
        }

        Assert.AreEqual(
            expected,
            opened.ContentType.Value,
            $"'{path}' should be served as {expected}.");
    }

    /// <summary>
    /// Unit test to verify that a path the package does not hold, or of a kind it never serves, opens nothing.
    /// </summary>
    /// <param name="path">The file's path.</param>
    [TestMethod]
    [DataRow("missing.js")]
    [DataRow("render.html")]
    [DataRow("Markpad.Adapter.Markdown.dll")]
    public void Open_NotInPackage_ReturnsNull(string path)
    {
        // Arrange (Given)
        AssetPath asset = new AssetPath(path);

        // Act (When)
        RenderAsset? opened = this._reader!.Open(asset);

        // Assert (Then)
        Assert.IsNull(
            opened,
            $"'{path}' should open nothing.");
    }

    #endregion Public Methods
}
