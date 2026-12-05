namespace Markpad.Test.Unit.Adapter.Documents.Contracts;

using System;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="SessionText"/> and <see cref="ContentHash"/>
/// structs, which refuse values the rest of the adapter could not trust.
/// </summary>
[TestClass]
public sealed class SessionTextTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that session text refuses a carriage return, since its line endings are held apart.
    /// </summary>
    /// <param name="value">The text to try.</param>
    [TestMethod]
    [DataRow("Beans\r\nPeas")]
    [DataRow("\r")]
    public void Constructor_CarriageReturn_ThrowsArgumentException(string value)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new SessionText(value);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "SessionText should refuse a carriage return.");
    }

    /// <summary>
    /// Unit test to verify that a content hash refuses anything but 64 lowercase hexadecimal digits.
    /// </summary>
    /// <param name="value">The hash to try.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789")]
    [DataRow("abcdef0123456789abcdef0123456789abcdef0123456789abcdef012345678")]
    [DataRow("ghijkl0123456789abcdef0123456789abcdef0123456789abcdef0123456789")]
    public void ContentHash_NotLowercaseSha256_ThrowsArgumentException(string value)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new ContentHash(value);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            $"ContentHash should refuse '{value}'.");
    }

    #endregion Public Methods
}
