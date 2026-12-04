namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="MarkdownSource"/> struct.
/// </summary>
[TestClass]
public sealed class MarkdownSourceTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a null document text is refused.
    /// </summary>
    [TestMethod]
    public void Constructor_NullText_ThrowsArgumentNullException()
    {
        // Arrange (Given)
        string? text = null;
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new MarkdownSource(text!);
        }
        catch (ArgumentNullException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "MarkdownSource should refuse null text.");
    }

    #endregion Public Methods
}
