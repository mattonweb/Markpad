namespace Markpad.Test.Unit.Adapter.Markdown;

using System;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ServiceCollectionExtensions"/> class.
/// </summary>
[TestClass]
public sealed class ServiceCollectionExtensionsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the registration gives one renderer for the whole application, and that it renders.
    /// </summary>
    [TestMethod]
    public void AddMarkdownAdapter_NewCollection_RegistersOneWorkingRenderer()
    {
        // Arrange (Given)
        ServiceCollection services = new ServiceCollection();

        // Act (When)
        services.AddMarkdownAdapter();

        // Assert (Then)
        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            IMarkdownRenderer first = provider.GetRequiredService<IMarkdownRenderer>();
            IMarkdownRenderer second = provider.GetRequiredService<IMarkdownRenderer>();
            Assert.AreSame(
                first,
                second,
                "The renderer should be a singleton.");
            MarkdownSource source = new MarkdownSource("**bold**");
            RenderedDocument document = first.Render(source, null, MarkdownAdapterTestHost.Options);
            Assert.AreEqual(
                "<p data-source-from=\"0\"><strong>bold</strong></p>",
                document.Body.Value.TrimEnd(),
                "The registered renderer should render.");
        }
    }

    /// <summary>
    /// Unit test to verify that the registration keeps a file system the host registered, and adds the real one only
    /// when there is none, so tests and the application can choose.
    /// </summary>
    [TestMethod]
    public void AddMarkdownAdapter_FileSystemRegistered_KeepsIt()
    {
        // Arrange (Given)
        MockFileSystem fileSystem = new MockFileSystem();
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<IFileSystem>(fileSystem);

        // Act (When)
        services.AddMarkdownAdapter();

        // Assert (Then)
        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            Assert.AreSame(
                fileSystem,
                provider.GetRequiredService<IFileSystem>(),
                "The host's file system should be kept.");
            Assert.IsNotNull(
                provider.GetRequiredService<IImageReader>(),
                "The image reader should be registered.");
        }
    }

    /// <summary>
    /// Unit test to verify that a null service collection is refused.
    /// </summary>
    [TestMethod]
    public void AddMarkdownAdapter_NullServices_ThrowsArgumentNullException()
    {
        // Arrange (Given)
        IServiceCollection? services = null;
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            services!.AddMarkdownAdapter();
        }
        catch (ArgumentNullException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "AddMarkdownAdapter should throw ArgumentNullException when the services are null.");
    }

    #endregion Public Methods
}
