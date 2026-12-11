namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="LinkFollower"/> follows a link to a heading or a block: in the
/// shown document, as a Ctrl+click in Live Preview or a <c>[[#Heading]]</c> wikilink makes one, and in another file,
/// as <c>[[Seed list#Sowing dates]]</c> or <c>[[Seed list#^bed-a]]</c> makes one.
/// </summary>
[TestClass]
public sealed class LinkFollowerTests
{
    /// <summary>
    /// The invented seed list's path.
    /// </summary>
    private const string SeedListPath = @"C:\garden\Seed list.md";

    /// <summary>
    /// A link's address for a heading in the seed list.
    /// </summary>
    private const string SeedListAddress = "Seed%20list.md#sowing-dates";

    /// <summary>
    /// Where each test's heading starts.
    /// </summary>
    private const int HeadingAt = 42;

    /// <summary>
    /// Where each test's block starts.
    /// </summary>
    private const int BlockAt = 7;

    #region Public Methods

    /// <summary>
    /// Unit test to verify that an anchor link reveals its heading, with the address's escapes undone, and shows no
    /// notice.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FollowAsync_AnchorOfHeading_RevealsHeading()
    {
        // Arrange (Given)
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, place => revealed.Add(place.Value));
        follower.Show(new DocumentPath(SeedListPath), [Heading("sowing-été")], []);

        // Act (When)
        string notice = await follower.FollowAsync(
            [Anchor("#sowing-%C3%A9t%C3%A9")],
            new LinkAddress("#sowing-%C3%A9t%C3%A9"));

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { HeadingAt }, revealed, "The heading should be revealed by its anchor.");
        Assert.AreEqual(string.Empty, notice, "Nothing should need saying.");
    }

    /// <summary>
    /// Unit test to verify that an anchor link to a block, <c>#^id</c>, reveals the block.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FollowAsync_AnchorOfBlock_RevealsBlock()
    {
        // Arrange (Given)
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, place => revealed.Add(place.Value));
        follower.Show(new DocumentPath(SeedListPath), [Heading("sowing-dates")], [Block("^bed-a")]);

        // Act (When)
        string notice = await follower.FollowAsync([Anchor("#^bed-a")], new LinkAddress("#^bed-a"));

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { BlockAt }, revealed, "The block should be revealed.");
        Assert.AreEqual(string.Empty, notice, "Nothing should need saying.");
    }

    /// <summary>
    /// Unit test to verify that an anchor no heading or block has gives a notice naming it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FollowAsync_AnchorOfNoHeading_ShowsNotice()
    {
        // Arrange (Given)
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, Unrevealed);

        // Act (When)
        string notice = await follower.FollowAsync([Anchor("#fn:1")], new LinkAddress("#fn:1"));

        // Assert (Then)
        Assert.AreEqual(
            "No heading or block here has the anchor #fn:1.",
            notice,
            "The notice should name the anchor.");
    }

    /// <summary>
    /// Unit test to verify that a link to a heading in the shown file, named by its file name, reveals the heading
    /// without opening the file again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FollowAsync_LinkToHeadingInShownFile_RevealsItWithoutOpening()
    {
        // Arrange (Given)
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, place => revealed.Add(place.Value));
        follower.Show(new DocumentPath(SeedListPath), [Heading("sowing-dates")], []);

        // Act (When)
        string notice = await follower.FollowAsync([SeedListAt("sowing-dates")], new LinkAddress(SeedListAddress));

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { HeadingAt }, revealed, "The heading should be revealed.");
        Assert.AreEqual(string.Empty, notice, "Nothing should need saying.");
    }

    /// <summary>
    /// Unit test to verify that a link to a heading in another file opens the file, then reveals the heading once,
    /// when the file is shown with headings: not while its headings are still to come.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Show_LinkToHeadingInAnotherFile_RevealsItOnceHeadingsArrive()
    {
        // Arrange (Given)
        List<string> opened = [];
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(
            new UnusedWindow(),
            path =>
            {
                opened.Add(path.Value);
                return Task.CompletedTask;
            },
            place => revealed.Add(place.Value));
        await follower.FollowAsync([SeedListAt("sowing-dates")], new LinkAddress(SeedListAddress));

        // Act (When)
        follower.Show(new DocumentPath(SeedListPath), [], []);
        follower.Show(new DocumentPath(SeedListPath), [Heading("sowing-dates")], []);
        follower.Show(new DocumentPath(SeedListPath), [Heading("sowing-dates")], []);

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { SeedListPath }, opened, "The linked file should be opened.");
        CollectionAssert.AreEqual(
            new[] { HeadingAt },
            revealed,
            "The heading should be revealed once, when the headings arrive.");
    }

    /// <summary>
    /// Unit test to verify that a link to a block in another file reveals the block when the file is shown, even
    /// when it has no headings.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Show_LinkToBlockInAnotherFile_RevealsBlock()
    {
        // Arrange (Given)
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(
            new UnusedWindow(),
            static _ => Task.CompletedTask,
            place => revealed.Add(place.Value));
        await follower.FollowAsync([SeedListAt("^bed-a")], new LinkAddress(SeedListAddress));

        // Act (When)
        follower.Show(new DocumentPath(SeedListPath), [], [Block("^bed-a")]);

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { BlockAt }, revealed, "The block should be revealed.");
    }

    /// <summary>
    /// Unit test to verify that another tab's headings do not reveal the heading a link named in a different file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Show_OtherFileShown_RevealsNothing()
    {
        // Arrange (Given)
        List<int> revealed = [];
        LinkFollower follower = new LinkFollower(
            new UnusedWindow(),
            static _ => Task.CompletedTask,
            place => revealed.Add(place.Value));
        await follower.FollowAsync([SeedListAt("sowing-dates")], new LinkAddress(SeedListAddress));

        // Act (When)
        follower.Show(new DocumentPath(@"C:\garden\Plan.md"), [Heading("sowing-dates")], []);

        // Assert (Then)
        Assert.IsEmpty(revealed, "No heading should be revealed in another file.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes an anchor link.
    /// </summary>
    /// <param name="address">Its address.</param>
    /// <returns>The link.</returns>
    private static DocumentLink Anchor(string address)
    {
        return new DocumentLink { Address = new LinkAddress(address), Kind = LinkKind.Anchor };
    }

    /// <summary>
    /// Makes a link to a heading or block in the invented seed list.
    /// </summary>
    /// <param name="anchor">The heading's or block's anchor.</param>
    /// <returns>The link.</returns>
    private static DocumentLink SeedListAt(string anchor)
    {
        return new DocumentLink
        {
            Address = new LinkAddress(SeedListAddress),
            Kind = LinkKind.Document,
            Path = new FilePath(SeedListPath),
            Anchor = new HeadingAnchor(anchor),
        };
    }

    /// <summary>
    /// Makes a heading with an anchor, at <see cref="HeadingAt"/>.
    /// </summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The heading.</returns>
    private static OutlineHeading Heading(string anchor)
    {
        return new OutlineHeading
        {
            Level = new HeadingLevel(2),
            Text = new HeadingText(anchor),
            Anchor = new HeadingAnchor(anchor),
            Position = new SourceOffset(HeadingAt),
        };
    }

    /// <summary>
    /// Makes a block an identifier names, at <see cref="BlockAt"/>.
    /// </summary>
    /// <param name="anchor">The anchor, <c>^id</c>.</param>
    /// <returns>The block.</returns>
    private static AnchoredBlock Block(string anchor)
    {
        return new AnchoredBlock { Anchor = new HeadingAnchor(anchor), Position = new SourceOffset(BlockAt) };
    }

    /// <summary>
    /// Stands for opening a document, which these tests never do.
    /// </summary>
    /// <param name="path">The document.</param>
    /// <returns>Never returns.</returns>
    private static Task Unused(FilePath path)
    {
        throw new AssertFailedException("No document should be opened: " + path.Value);
    }

    /// <summary>
    /// Stands for scrolling, which these tests never do.
    /// </summary>
    /// <param name="place">The place.</param>
    private static void Unrevealed(SourceOffset place)
    {
        throw new AssertFailedException("Nothing should be revealed: " + place.Value);
    }

    #endregion Private Methods

    #region Private Classes

    /// <summary>
    /// A window these tests never ask anything of.
    /// </summary>
    private sealed class UnusedWindow : IWindowServices
    {
        /// <inheritdoc/>
        public Task<DocumentLocation?> PickDocumentAsync() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickImageAsync(string? folder) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SaveChoice> AskSaveChangesAsync(string name) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> ConfirmOpenAsync(string target) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsChoice> ShowSettingsAsync(SettingsViewModel editor) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> LaunchAsync(Uri address) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> LaunchAsync(FilePath path) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> OpenFolderAsync(string folder) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task CopyTextAsync(string text) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task CopyRichTextAsync(string html, string text) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Close() => throw new NotSupportedException();
    }

    #endregion
}
