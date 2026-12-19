namespace Markpad.Test.Unit.Orchestrator.Export.Services;

using System.Collections.Generic;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Export.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ImageLinks"/> class.
/// </summary>
[TestClass]
public sealed class ImageLinksTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each address in a <c>srcset</c> is replaced and the comma between candidates stays,
    /// including after a candidate written with no descriptor.
    /// </summary>
    [TestMethod]
    public void Rewrite_SourceSet_KeepsCommasBetweenCandidates()
    {
        // Arrange (Given)
        string first = "0123456789abcdef0123456789abcdef";
        string second = "fedcba9876543210fedcba9876543210";
        string html = $"<img srcset=\"{ImageLinks.Base.AbsoluteUri}{first}/bed%2C%20small.png, "
            + $"{ImageLinks.Base.AbsoluteUri}{second}/bed.png 2x\">";
        Dictionary<ImageToken, string> addresses = new Dictionary<ImageToken, string>
        {
            [new ImageToken(first)] = "images/bed-small.png",
            [new ImageToken(second)] = "images/bed.png",
        };

        // Act (When)
        string result = ImageLinks.Rewrite(html, addresses);

        // Assert (Then)
        Assert.AreEqual(
            "<img srcset=\"images/bed-small.png, images/bed.png 2x\">",
            result,
            "Each address should be replaced and the comma between them kept.");
    }

    #endregion Public Methods
}
