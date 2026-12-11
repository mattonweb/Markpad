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
/// as a Ctrl+click in Live Preview or a <c>[[#Heading]]</c> wikilink makes one.
/// </summary>
[TestClass]
public sealed class LinkFollowerTests
{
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

    #endregion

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
