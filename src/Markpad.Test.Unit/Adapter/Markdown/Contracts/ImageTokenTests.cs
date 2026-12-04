namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ImageToken"/> struct.
/// </summary>
[TestClass]
public sealed class ImageTokenTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a token is 32 lowercase hexadecimal digits and nothing else, so an address from a
    /// page cannot smuggle a path into it.
    /// </summary>
    /// <param name="value">The value to try.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("0123456789abcdef0123456789abcde")]
    [DataRow("0123456789ABCDEF0123456789ABCDEF")]
    [DataRow("..\\..\\windows\\win.ini0123456789")]
    public void Constructor_NotThirtyTwoLowercaseHexDigits_ThrowsArgumentException(string value)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new ImageToken(value);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            $"ImageToken should refuse '{value}'.");
    }

    /// <summary>
    /// Unit test to verify that a well-formed token is kept as given.
    /// </summary>
    [TestMethod]
    public void Constructor_ThirtyTwoLowercaseHexDigits_KeepsValue()
    {
        // Arrange (Given)
        string value = "0123456789abcdef0123456789abcdef";

        // Act (When)
        ImageToken token = new ImageToken(value);

        // Assert (Then)
        Assert.AreEqual(
            value,
            token.Value,
            "The token should keep its value.");
    }

    #endregion Public Methods
}
