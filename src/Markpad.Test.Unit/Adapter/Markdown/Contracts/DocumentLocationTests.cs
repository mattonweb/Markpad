namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="DocumentLocation"/> struct.
/// </summary>
[TestClass]
public sealed class DocumentLocationTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a location must be a full path, since relative addresses resolve against it.
    /// </summary>
    /// <param name="value">The value to try.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow(@"notes\plan.md")]
    [DataRow(@"\notes\plan.md")]
    public void Constructor_NotFullPath_ThrowsArgumentException(string value)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new DocumentLocation(value);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            $"DocumentLocation should refuse '{value}'.");
    }

    #endregion Public Methods
}
