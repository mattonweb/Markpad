namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="PageMessageReader"/> reads an error the page's scripts threw
/// (PRD QUAL-4).
/// </summary>
[TestClass]
public sealed class PageMessageReaderErrorTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a page error is read with its kind and its frames, in order.
    /// </summary>
    [TestMethod]
    public void Read_PageError_ReadsKindAndFrames()
    {
        // Arrange (Given)
        const string Body = "{\"type\":\"pageError\",\"name\":\"TypeError\","
            + "\"frames\":[\"at step0 (document.js:1:2)\",\"at step1 (document.js:1:9)\"]}";

        // Act (When)
        PageErrorReported? message = PageMessageReader.Read(Body) as PageErrorReported;

        // Assert (Then)
        Assert.AreEqual("TypeError", message?.Name, "The error's kind should be read.");
        CollectionAssert.AreEqual(
            new[] { "at step0 (document.js:1:2)", "at step1 (document.js:1:9)" },
            message?.Frames,
            "The frames should be read in order.");
        Assert.IsNull(message?.Doing, "An error nothing caught should not say what the page was doing.");
    }

    /// <summary>
    /// Unit test to verify that an error the page caught is read with what the page was doing.
    /// </summary>
    [TestMethod]
    public void Read_CaughtPageError_ReadsWhatThePageWasDoing()
    {
        // Arrange (Given)
        const string Body = "{\"type\":\"pageError\",\"name\":\"Error\",\"frames\":[],\"doing\":\"drawing a diagram\"}";

        // Act (When)
        PageErrorReported? message = PageMessageReader.Read(Body) as PageErrorReported;

        // Assert (Then)
        Assert.AreEqual("drawing a diagram", message?.Doing, "What the page was doing should be read.");
    }

    /// <summary>
    /// Unit test to verify that a page error without its frames is dropped.
    /// </summary>
    [TestMethod]
    public void Read_PageErrorWithoutFrames_IsDropped()
    {
        // Arrange (Given)
        const string Body = "{\"type\":\"pageError\",\"name\":\"TypeError\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(Body);

        // Assert (Then)
        Assert.IsNull(message, "A page error without its frames should be dropped.");
    }

    #endregion Public Methods
}
