namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="HeadingLevel"/> struct.
/// </summary>
[TestClass]
public sealed class HeadingLevelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a heading level outside 1 to 6 is refused, since Markdown has no such heading.
    /// </summary>
    /// <param name="level">The level to try.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    public void Constructor_OutsideOneToSix_ThrowsArgumentOutOfRangeException(int level)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new HeadingLevel(level);
        }
        catch (ArgumentOutOfRangeException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            $"HeadingLevel should refuse {level}.");
    }

    #endregion Public Methods
}
