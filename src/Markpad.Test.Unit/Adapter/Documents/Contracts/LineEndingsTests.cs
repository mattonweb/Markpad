namespace Markpad.Test.Unit.Adapter.Documents.Contracts;

using Markpad.Adapter.Documents.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="LineEndings"/> class.
/// </summary>
[TestClass]
public sealed class LineEndingsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that neighboring runs with the same ending merge and empty runs are dropped, so two
    /// values that describe the same endings are equal.
    /// </summary>
    [TestMethod]
    public void Constructor_SplitRuns_EqualsMergedRuns()
    {
        // Arrange (Given)
        LineEndings split = new LineEndings(
        [
            Run(LineEnding.LineFeed, 2),
            Run(LineEnding.CarriageReturnLineFeed, 0),
            Run(LineEnding.LineFeed, 3),
        ]);

        // Act (When)
        LineEndings merged = new LineEndings([Run(LineEnding.LineFeed, 5)]);

        // Assert (Then)
        Assert.AreEqual(
            merged,
            split,
            "The same endings should be equal however their runs were given.");
        Assert.AreEqual(
            merged.GetHashCode(),
            split.GetHashCode(),
            "Equal values should hash the same.");
        Assert.AreEqual(
            1,
            split.Runs.Length,
            "The runs should be merged into one.");
    }

    /// <summary>
    /// Unit test to verify that the predominant ending is the one most breaks have, and ties go to LF.
    /// </summary>
    /// <param name="lineFeeds">How many LF breaks.</param>
    /// <param name="windows">How many CRLF breaks.</param>
    /// <param name="expected">The expected predominant ending.</param>
    [TestMethod]
    [DataRow(1, 3, LineEnding.CarriageReturnLineFeed)]
    [DataRow(3, 1, LineEnding.LineFeed)]
    [DataRow(2, 2, LineEnding.LineFeed)]
    public void Predominant_MixedRuns_IsMostCommonEnding(int lineFeeds, int windows, LineEnding expected)
    {
        // Arrange (Given)
        LineEndings endings = new LineEndings(
        [
            Run(LineEnding.LineFeed, lineFeeds),
            Run(LineEnding.CarriageReturnLineFeed, windows),
        ]);

        // Act (When)
        LineEnding? predominant = endings.Predominant;

        // Assert (Then)
        Assert.AreEqual(
            expected,
            predominant,
            "The most common ending should be predominant.");
        Assert.AreEqual(
            lineFeeds + windows,
            endings.Breaks.Value,
            "Breaks should count every run.");
    }

    /// <summary>
    /// Unit test to verify that two texts with no line breaks and different next ones differ, but are written the same.
    /// </summary>
    [TestMethod]
    public void WritesAs_NoBreaksWithOtherNext_TrueThoughNotEqual()
    {
        // Arrange (Given)
        LineEndings lineFeed = new LineEndings([], LineEnding.LineFeed);

        // Act (When)
        bool same = lineFeed.WritesAs(LineEndings.None);

        // Assert (Then)
        Assert.IsTrue(same, "Neither has a line break to write.");
        Assert.AreNotEqual(LineEndings.None, lineFeed, "Their next new lines end in different ways.");
    }

    /// <summary>
    /// Unit test to verify that a document of one line has no predominant ending.
    /// </summary>
    [TestMethod]
    public void Predominant_None_IsNull()
    {
        // Arrange (Given)
        LineEndings endings = LineEndings.None;

        // Act (When)
        LineEnding? predominant = endings.Predominant;

        // Assert (Then)
        Assert.IsNull(
            predominant,
            "A document with no line breaks has no predominant ending.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a run.
    /// </summary>
    /// <param name="ending">The ending.</param>
    /// <param name="count">How many breaks end that way.</param>
    /// <returns>The run.</returns>
    private static LineEndingRun Run(LineEnding ending, int count)
    {
        return new LineEndingRun { Ending = ending, Count = new LineCount(count) };
    }

    #endregion Private Methods
}
