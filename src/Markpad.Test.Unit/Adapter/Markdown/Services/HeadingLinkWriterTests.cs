namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the links <see cref="HeadingLinkWriter"/> writes for the outline's Copy link to
/// heading (PRD NAV-7): a wikilink in a vault, and a Markdown link to the heading's anchor elsewhere.
/// </summary>
[TestClass]
public sealed class HeadingLinkWriterTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a heading in a vault's note is linked as Obsidian links it, by the note's name without
    /// its <c>.md</c> and the heading's text.
    /// </summary>
    [TestMethod]
    public void Write_NoteInVault_WritesWikilink()
    {
        // Arrange (Given)
        HeadingLinkWriter writer = CreateWriter(MarkdownAdapterTestHost.CreateGarden());

        // Act (When)
        string? link = writer.Write(MarkdownAdapterTestHost.Location, Heading("Planting bulbs", "planting-bulbs"));

        // Assert (Then)
        Assert.AreEqual("[[plan#Planting bulbs]]", link, "A vault's note should get a wikilink to the heading.");
    }

    /// <summary>
    /// Unit test to verify that a wikilink leaves out the characters that would end its target or start its alias.
    /// </summary>
    [TestMethod]
    public void Write_HeadingWithReservedCharacters_LeavesThemOutOfWikilink()
    {
        // Arrange (Given)
        HeadingLinkWriter writer = CreateWriter(MarkdownAdapterTestHost.CreateGarden());

        // Act (When)
        string? link = writer.Write(MarkdownAdapterTestHost.Location, Heading("C# | [notes]", "c--notes"));

        // Assert (Then)
        Assert.AreEqual("[[plan#C  notes]]", link, "The wikilink should keep the heading's other characters.");
    }

    /// <summary>
    /// Unit test to verify that a heading outside a vault is linked by a Markdown link to the file and its anchor,
    /// with the file name's space encoded and the text's brackets escaped.
    /// </summary>
    [TestMethod]
    public void Write_DocumentOutsideVault_WritesMarkdownLinkToAnchor()
    {
        // Arrange (Given)
        HeadingLinkWriter writer = CreateWriter(new MockFileSystem());
        DocumentLocation document = new DocumentLocation(@"C:\docs\garden guide.md");

        // Act (When)
        string? link = writer.Write(document, Heading("Bulbs [spring]", "bulbs-spring"));

        // Assert (Then)
        Assert.AreEqual(
            @"[Bulbs \[spring\]](garden%20guide.md#bulbs-spring)",
            link,
            "The link should name the file and the heading's anchor.");
    }

    /// <summary>
    /// Unit test to verify that a tab never saved links to the anchor alone.
    /// </summary>
    [TestMethod]
    public void Write_DocumentNeverSaved_WritesLinkToAnchorAlone()
    {
        // Arrange (Given)
        HeadingLinkWriter writer = CreateWriter(new MockFileSystem());

        // Act (When)
        string? link = writer.Write(null, Heading("Getting started", "getting-started"));

        // Assert (Then)
        Assert.AreEqual("[Getting started](#getting-started)", link, "The link should name no file.");
    }

    /// <summary>
    /// Unit test to verify that a heading Markdig gives no anchor has no Markdown link to write.
    /// </summary>
    [TestMethod]
    public void Write_HeadingWithoutAnchorOutsideVault_ReturnsNull()
    {
        // Arrange (Given)
        HeadingLinkWriter writer = CreateWriter(new MockFileSystem());
        DocumentLocation document = new DocumentLocation(@"C:\docs\guide.md");

        // Act (When)
        string? link = writer.Write(document, Heading("!!!", string.Empty));

        // Assert (Then)
        Assert.IsNull(link, "A heading with no anchor should have no Markdown link.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes the writer over a file system.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <returns>The writer.</returns>
    private static HeadingLinkWriter CreateWriter(MockFileSystem fileSystem)
    {
        return new HeadingLinkWriter(new VaultRoots(fileSystem, TimeProvider.System));
    }

    /// <summary>
    /// Makes a level-two heading at the start of the text.
    /// </summary>
    /// <param name="text">Its text.</param>
    /// <param name="anchor">Its anchor.</param>
    /// <returns>The heading.</returns>
    private static OutlineHeading Heading(string text, string anchor)
    {
        return new OutlineHeading
        {
            Level = new HeadingLevel(2),
            Text = new HeadingText(text),
            Anchor = new HeadingAnchor(anchor),
            Position = new SourceOffset(0),
        };
    }

    #endregion
}
