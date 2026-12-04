namespace Markpad.Test.Unit.Adapter.Markdown.Contracts;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="AssetPath"/> struct.
/// </summary>
[TestClass]
public sealed class AssetPathTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a path that could climb out of the asset set, or name anything but a file in it, is
    /// refused, so an address from the page cannot reach another resource.
    /// </summary>
    /// <param name="value">The value to try.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("../secrets.txt")]
    [DataRow("fonts/../../render.js")]
    [DataRow("/render.js")]
    [DataRow("fonts//render.js")]
    [DataRow("fonts\\render.js")]
    [DataRow(".hidden.js")]
    [DataRow("render.js?v=1")]
    [DataRow("C:render.js")]
    public void Constructor_NotAnAssetPath_ThrowsArgumentException(string value)
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = new AssetPath(value);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            $"AssetPath should refuse '{value}'.");
    }

    /// <summary>
    /// Unit test to verify that the paths the build writes are accepted as given.
    /// </summary>
    /// <param name="value">The path.</param>
    [TestMethod]
    [DataRow("render.js")]
    [DataRow("chunks/mermaid.core-Cdq_Ojwh.js")]
    [DataRow("fonts/KaTeX_AMS-Regular-BQhdFMY1.woff2")]
    public void Constructor_AssetPath_KeepsValue(string value)
    {
        // Arrange (Given)
        string expected = value;

        // Act (When)
        AssetPath path = new AssetPath(value);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            path.Value,
            "The path should keep its value.");
    }

    #endregion Public Methods
}
