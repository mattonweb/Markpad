namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="SourceOffset"/> struct.
/// </summary>
[TestClass]
public sealed class SourceOffsetTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a negative source offset is refused.
    /// </summary>
    [TestMethod]
    public void Constructor_Negative_ThrowsArgumentOutOfRangeException()
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new SourceOffset(-1);
        }
        catch (ArgumentOutOfRangeException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "SourceOffset should refuse a negative offset.");
    }

    #endregion Public Methods
}
