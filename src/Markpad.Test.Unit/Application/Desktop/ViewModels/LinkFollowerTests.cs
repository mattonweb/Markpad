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
/// Contains unit tests for verifying how <see cref="LinkFollower"/> follows a link to a heading in the shown document,
/// as a Ctrl+click in Live Preview or a <c>[[#Heading]]</c> wikilink makes one, and a link to a heading in another
/// file, as <c>[[Seed list#Sowing dates]]</c> makes one.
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
        List<string> revealed = [];
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, anchor =>
        {
            revealed.Add(anchor);
            return true;
        });

        // Act (When)
        string notice = await follower.FollowAsync(
            [Anchor("#sowing-%C3%A9t%C3%A9")],
            new LinkAddress("#sowing-%C3%A9t%C3%A9"));

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "sowing-été" },
            revealed,
            "The heading should be revealed by its unescaped anchor.");
        Assert.AreEqual(
            string.Empty,
            notice,
            "Nothing should need saying.");
    }

    /// <summary>
    /// Unit test to verify that an anchor no heading has gives a notice naming it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task FollowAsync_AnchorOfNoHeading_ShowsNotice()
    {
        // Arrange (Given)
        LinkFollower follower = new LinkFollower(new UnusedWindow(), Unused, static _ => false);

        // Act (When)
        string notice = await follower.FollowAsync([Anchor("#fn:1")], new LinkAddress("#fn:1"));

        // Assert (Then)
        Assert.AreEqual(
            "No heading here has the anchor #fn:1.",
            notice,
            "The notice should name the anchor.");
    }

    /// <summary>
    /// Unit test to verify that a link to a heading in another file opens the file, then scrolls to the heading once,
    /// when the file is shown with headings: not while its headings are still to come.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RevealAwaited_LinkToHeadingInAnotherFile_RevealsItOnceHeadingsArrive()
    {
        // Arrange (Given)
        List<string> opened = [];
        List<string> revealed = [];
        LinkFollower follower = new LinkFollower(
            new UnusedWindow(),
            path =>
            {
                opened.Add(path.Value);
                return Task.CompletedTask;
            },
            anchor =>
            {
                revealed.Add(anchor);
                return true;
            });
        await follower.FollowAsync([SeedListAt("sowing-dates")], new LinkAddress(SeedListAddress));

        // Act (When)
        follower.RevealAwaited(new DocumentPath(SeedListPath), []);
        follower.RevealAwaited(new DocumentPath(SeedListPath), [Heading("sowing-dates")]);
        follower.RevealAwaited(new DocumentPath(SeedListPath), [Heading("sowing-dates")]);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { SeedListPath },
            opened,
            "The linked file should be opened.");
        CollectionAssert.AreEqual(
            new[] { "sowing-dates" },
            revealed,
            "The heading should be revealed once, when the headings arrive.");
    }

    /// <summary>
    /// Unit test to verify that another tab's headings do not scroll to the heading a link named in a different file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task RevealAwaited_OtherFileShown_RevealsNothing()
    {
        // Arrange (Given)
        List<string> revealed = [];
        LinkFollower follower = new LinkFollower(new UnusedWindow(), static _ => Task.CompletedTask, anchor =>
        {
            revealed.Add(anchor);
            return true;
        });
        await follower.FollowAsync([SeedListAt("sowing-dates")], new LinkAddress(SeedListAddress));

        // Act (When)
        follower.RevealAwaited(new DocumentPath(@"C:\garden\Plan.md"), [Heading("sowing-dates")]);

        // Assert (Then)
        Assert.IsEmpty(
            revealed,
            "No heading should be revealed in another file.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes a link to a heading in the invented seed list.
    /// </summary>
    /// <param name="anchor">The heading's anchor.</param>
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
    /// Makes a heading with an anchor.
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
            Position = new SourceOffset(0),
        };
    }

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
    /// Stands for opening a document, which these tests never do.
    /// </summary>
    /// <param name="path">The document.</param>
    /// <returns>Never returns.</returns>
    private static Task Unused(FilePath path)
    {
        throw new AssertFailedException("No document should be opened: " + path.Value);
    }

    #endregion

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
