namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the outline's Copy link to heading (PRD NAV-7) in <see cref="OutlineViewModel"/>.
/// </summary>
[TestClass]
public sealed class OutlineViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that copying a heading's link puts the link written for that heading on the clipboard.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CopyLinkCommand_HeadingWithLink_CopiesLink()
    {
        // Arrange (Given)
        List<string> copied = [];
        OutlineViewModel outline = new OutlineViewModel(
            static _ => { },
            static heading => "[[plan#" + heading.Text.Value + "]]",
            text =>
            {
                copied.Add(text);
                return Task.CompletedTask;
            });
        outline.Show([Heading("Getting started", "getting-started"), Heading("Bulbs", "bulbs")]);

        // Act (When)
        await outline.CopyLinkCommand.ExecuteAsync(outline.Headings[1]);

        // Assert (Then)
        CollectionAssert.AreEqual(new[] { "[[plan#Bulbs]]" }, copied, "The second heading's link should be copied.");
    }

    /// <summary>
    /// Unit test to verify that a heading with no link cannot be copied, and copying it leaves the clipboard alone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CopyLinkCommand_HeadingWithoutLink_CannotCopy()
    {
        // Arrange (Given)
        List<string> copied = [];
        OutlineViewModel outline = new OutlineViewModel(
            static _ => { },
            static _ => null,
            text =>
            {
                copied.Add(text);
                return Task.CompletedTask;
            });
        outline.Show([Heading("!!!", string.Empty)]);

        // Act (When)
        bool canCopy = outline.CopyLinkCommand.CanExecute(outline.Headings[0]);
        await outline.CopyLinkCommand.ExecuteAsync(outline.Headings[0]);

        // Assert (Then)
        Assert.IsFalse(canCopy, "A heading with no link should not offer to copy one.");
        Assert.IsEmpty(copied, "Nothing should be copied.");
    }

    #endregion

    #region Private Methods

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
