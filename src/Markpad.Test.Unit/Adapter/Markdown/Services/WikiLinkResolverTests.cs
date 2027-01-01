namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="WikiLinkResolver"/> finds the file a wikilink names (PRD OBS-2,
/// OBS-3). The rendering goldens cover the common cases; these cover time, the edge of a vault, and names refused.
/// </summary>
[TestClass]
public sealed class WikiLinkResolverTests
{
    /// <summary>
    /// The clock the vault's caches read.
    /// </summary>
    private FakeTimeProvider? _clock;

    /// <summary>
    /// Makes a fresh clock before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 9, 0, 0, TimeSpan.Zero));
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a note written after the vault was indexed is found once the index is more than five
    /// seconds old, and not before.
    /// </summary>
    [TestMethod]
    public void Resolve_NoteWrittenAfterIndexing_FoundOnceIndexIsStale()
    {
        // Arrange (Given)
        MockFileSystem fileSystem = MarkdownAdapterTestHost.CreateGarden();
        WikiLinkResolver resolver = this.CreateResolver(fileSystem);
        WikiResolution before = resolver.Resolve(Target("Beans"), Scope(MarkdownAdapterTestHost.Location));
        fileSystem.AddFile(@"C:\garden\beds\Beans.md", new MockFileData("# Beans"));

        // Act (When)
        WikiResolution soon = resolver.Resolve(Target("Beans"), Scope(MarkdownAdapterTestHost.Location));
        this._clock!.Advance(TimeSpan.FromSeconds(6));
        WikiResolution later = resolver.Resolve(Target("Beans"), Scope(MarkdownAdapterTestHost.Location));

        // Assert (Then)
        Assert.IsNull(
            before.Path,
            "The note should not be found before it is written.");
        Assert.IsNull(
            soon.Path,
            "A fresh index should not be rebuilt on every miss.");
        Assert.AreEqual(
            "../beds/Beans.md",
            later.Href,
            "A stale index should be rebuilt on a miss, and the note found.");
    }

    /// <summary>
    /// Unit test to verify that a document outside any vault finds notes in its own folder and the folders under it,
    /// and nowhere else.
    /// </summary>
    /// <param name="name">The name the wikilink gives.</param>
    /// <param name="expected">The address expected, or <see langword="null"/> when it should not be found.</param>
    [TestMethod]
    [DataRow("Beans", "sub/Beans.md")]
    [DataRow("Peas", null)]
    public void Resolve_OutsideVault_SearchesDocumentFolder(string name, string? expected)
    {
        // Arrange (Given)
        MockFileSystem fileSystem = new MockFileSystem();
        fileSystem.AddFile(@"C:\loose\plan.md", new MockFileData("[[Beans]]"));
        fileSystem.AddFile(@"C:\loose\sub\Beans.md", new MockFileData("# Beans"));
        fileSystem.AddFile(@"C:\other\Peas.md", new MockFileData("# Peas"));
        WikiLinkResolver resolver = this.CreateResolver(fileSystem);

        // Act (When)
        WikiResolution resolution = resolver.Resolve(Target(name), Scope(new DocumentLocation(@"C:\loose\plan.md")));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            resolution.Path is null ? null : resolution.Href,
            "Only the document's folder and those under it should be searched.");
    }

    /// <summary>
    /// Unit test to verify that a name with an extension is looked for as written, without <c>.md</c> added.
    /// </summary>
    /// <param name="name">The name the wikilink gives.</param>
    /// <param name="expected">The address expected.</param>
    [TestMethod]
    [DataRow("Compost.md", "../Compost.md")]
    [DataRow("tomato.png", "../attachments/tomato.png")]
    public void Resolve_NameWithExtension_FindsFileAsWritten(string name, string expected)
    {
        // Arrange (Given)
        WikiLinkResolver resolver = this.CreateResolver(MarkdownAdapterTestHost.CreateGarden());

        // Act (When)
        WikiResolution resolution = resolver.Resolve(Target(name), Scope(MarkdownAdapterTestHost.Location));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            resolution.Href,
            "The file should be found by the name as written.");
    }

    /// <summary>
    /// Unit test to verify that a name with any Markdown extension names that file, even beside a note whose own name
    /// is the same with <c>.md</c> after it.
    /// </summary>
    /// <param name="name">The name the wikilink gives.</param>
    [TestMethod]
    [DataRow("Beans.markdown")]
    [DataRow("Beans.mdown")]
    [DataRow("Beans.mkd")]
    public void Resolve_MarkdownExtension_TakesTheNameAsWritten(string name)
    {
        // Arrange (Given)
        MockFileSystem fileSystem = MarkdownAdapterTestHost.CreateGarden();
        fileSystem.AddFile(@"C:\garden\beds\" + name, new MockFileData("# Beans"));
        fileSystem.AddFile(@"C:\garden\beds\" + name + ".md", new MockFileData("# Other"));
        WikiLinkResolver resolver = this.CreateResolver(fileSystem);

        // Act (When)
        WikiResolution resolution = resolver.Resolve(Target(name), Scope(MarkdownAdapterTestHost.Location));

        // Assert (Then)
        Assert.AreEqual("../beds/" + name, resolution.Href, "The file named should be the one found.");
    }

    /// <summary>
    /// Unit test to verify that a name holding a drive, or a character no Windows file name can hold, is left
    /// unresolved rather than looked for.
    /// </summary>
    /// <param name="name">The name the wikilink gives.</param>
    [TestMethod]
    [DataRow("C:/garden/Compost")]
    [DataRow("Com*post")]
    [DataRow("Com?post")]
    [DataRow("\"Compost\"")]
    public void Resolve_UnsafeName_IsUnresolved(string name)
    {
        // Arrange (Given)
        WikiLinkResolver resolver = this.CreateResolver(MarkdownAdapterTestHost.CreateGarden());

        // Act (When)
        WikiResolution resolution = resolver.Resolve(Target(name), Scope(MarkdownAdapterTestHost.Location));

        // Assert (Then)
        Assert.IsNull(
            resolution.Path,
            "The name should not be looked for.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes a wikilink's target with no heading or label.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The target.</returns>
    private static WikiTarget Target(string name)
    {
        return new WikiTarget { Written = name, Path = name };
    }

    /// <summary>
    /// Makes the scope of a document shown on its own.
    /// </summary>
    /// <param name="location">The document.</param>
    /// <returns>The scope.</returns>
    private static LinkScope Scope(DocumentLocation location)
    {
        return new LinkScope { Location = location, Page = location, Embedders = [] };
    }

    /// <summary>
    /// Makes the resolver over a file system, with the test's clock.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <returns>The resolver.</returns>
    private WikiLinkResolver CreateResolver(MockFileSystem fileSystem)
    {
        return new WikiLinkResolver(
            new VaultRoots(fileSystem, this._clock!),
            new VaultIndex(fileSystem, this._clock!),
            fileSystem);
    }

    #endregion
}
