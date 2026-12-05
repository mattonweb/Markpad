namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="LineEndingCodec"/> separates text from its line endings and
/// joins them again (docs/SDD.md section 5.1).
/// </summary>
[TestClass]
public sealed class LineEndingCodecTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that splitting text joins its lines with <c>\n</c> and records each break's ending.
    /// </summary>
    [TestMethod]
    public void Split_MixedEndings_RecordsEachBreak()
    {
        // Arrange (Given)
        const string Raw = "Beans\r\nPeas\rSow\nWater\r\r\n";

        // Act (When)
        DocumentText split = LineEndingCodec.Split(Raw);

        // Assert (Then)
        Assert.AreEqual(
            "Beans\nPeas\nSow\nWater\n\n",
            split.Text.Value,
            "Every break should become \\n.");
        CollectionAssert.AreEqual(
            new[]
            {
                LineEnding.CarriageReturnLineFeed,
                LineEnding.CarriageReturn,
                LineEnding.LineFeed,
                LineEnding.CarriageReturn,
                LineEnding.CarriageReturnLineFeed,
            },
            LineEndingCodec.Expand(split.LineEndings).ToArray(),
            "A CR followed by CRLF should be two breaks.");
    }

    /// <summary>
    /// Unit test to verify that joining a split gives back the text it was split from.
    /// </summary>
    /// <param name="raw">The text as on disk.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("Beans")]
    [DataRow("\r\n")]
    [DataRow("Beans\r\nPeas\rSow\nWater\r\r\n")]
    [DataRow("\n\n\r\r\n\r")]
    public void Join_SplitText_GivesOriginal(string raw)
    {
        // Arrange (Given)
        DocumentText split = LineEndingCodec.Split(raw);

        // Act (When)
        string joined = LineEndingCodec.Join(split);

        // Assert (Then)
        Assert.AreEqual(
            raw,
            joined,
            "Split then join should give the original text.");
    }

    /// <summary>
    /// Unit test to verify that a break with no recorded ending takes the most common ending.
    /// </summary>
    [TestMethod]
    public void Join_MoreBreaksThanEndings_UsesPredominantEnding()
    {
        // Arrange (Given)
        DocumentText document = new DocumentText
        {
            Text = new SessionText("Beans\nPeas\nSow"),
            LineEndings = LineEndingCodec.ToRuns([LineEnding.CarriageReturn]),
        };

        // Act (When)
        string joined = LineEndingCodec.Join(document);

        // Assert (Then)
        Assert.AreEqual(
            "Beans\rPeas\rSow",
            joined,
            "The unrecorded break should take the document's ending.");
    }

    #endregion Public Methods
}
