namespace Markpad.Test.Unit.Adapter.Documents.Services;

using System.Collections.Immutable;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="ChangeApplier"/> applies an editor's change sets: the text
/// changes, untouched lines keep their endings, and new lines take the document's most common ending (PRD SAVE-2).
/// </summary>
[TestClass]
public sealed class ChangeApplierTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a change set rewrites the text and keeps or assigns each line's ending, shown by the
    /// text it would write to disk.
    /// </summary>
    /// <param name="original">The text as on disk.</param>
    /// <param name="from">Where the replaced range starts in the session text.</param>
    /// <param name="to">Where the replaced range ends in the session text.</param>
    /// <param name="inserted">The text inserted in its place.</param>
    /// <param name="expected">The text as it would be written to disk afterwards.</param>
    [TestMethod]
    [DataRow("Beans\r\nPeas\nSow\r\n", 6, 10, "Green peas", "Beans\r\nGreen peas\nSow\r\n")]
    [DataRow("Beans\r\nPeas\nSow\r\n", 5, 5, "\nWater", "Beans\r\nWater\r\nPeas\nSow\r\n")]
    [DataRow("Beans\r\nPeas\nSow", 5, 6, "", "BeansPeas\nSow")]
    [DataRow("Beans\nPeas\r\nSow\r\n", 0, 10, "Kale", "Kale\r\nSow\r\n")]
    [DataRow("Beans\r\nPeas\nKale\r\n", 6, 10, "Peas\nSow", "Beans\r\nPeas\r\nSow\nKale\r\n")]
    [DataRow("", 0, 0, "Beans\nPeas", "Beans\r\nPeas")]
    [DataRow("Beans\nPeas\n", 11, 11, "Sow\n", "Beans\nPeas\nSow\n")]
    public void Apply_OneChange_KeepsEndingsOfUntouchedLines(
        string original,
        int from,
        int to,
        string inserted,
        string expected)
    {
        // Arrange (Given)
        ChangeApplier applier = new ChangeApplier();
        DocumentText current = LineEndingCodec.Split(original);
        ChangeSet changes = Changes(Change(from, to, inserted));

        // Act (When)
        DocumentText? result = applier.Apply(current, changes);

        // Assert (Then)
        Assert.IsNotNull(
            result,
            "The change set should apply.");
        Assert.AreEqual(
            expected,
            LineEndingCodec.Join(result),
            "The edited text should keep the endings of the lines the change did not touch.");
        Assert.AreEqual(
            result.Text.Value.Split('\n').Length - 1,
            result.LineEndings.Breaks.Value,
            "Every line break should have one recorded ending.");
    }

    /// <summary>
    /// Unit test to verify that several changes in one set apply against the text as it was before the set.
    /// </summary>
    [TestMethod]
    public void Apply_SeveralChanges_AppliesEachAgainstOriginalPositions()
    {
        // Arrange (Given)
        ChangeApplier applier = new ChangeApplier();
        DocumentText current = LineEndingCodec.Split("Beans\r\nPeas\r\nSow\r\n");
        ChangeSet changes = Changes(Change(0, 5, "Broad beans"), Change(11, 14, "Harvest\nStore"));

        // Act (When)
        DocumentText? result = applier.Apply(current, changes);

        // Assert (Then)
        Assert.AreEqual(
            "Broad beans\r\nPeas\r\nHarvest\r\nStore\r\n",
            LineEndingCodec.Join(result!),
            "Both changes should apply, each at its original position.");
    }

    /// <summary>
    /// Unit test to verify that a change set whose ranges run past the text or overlap is refused, so the session
    /// resynchronizes rather than corrupting the text (docs/SDD.md section 5.3).
    /// </summary>
    /// <param name="firstFrom">Where the first range starts.</param>
    /// <param name="firstTo">Where the first range ends.</param>
    /// <param name="secondFrom">Where the second range starts.</param>
    /// <param name="secondTo">Where the second range ends.</param>
    [TestMethod]
    [DataRow(0, 3, 2, 4)]
    [DataRow(4, 4, 0, 1)]
    [DataRow(0, 1, 5, 99)]
    [DataRow(3, 2, 4, 4)]
    public void Apply_RangesOutOfOrderOrOutside_ReturnsNull(int firstFrom, int firstTo, int secondFrom, int secondTo)
    {
        // Arrange (Given)
        ChangeApplier applier = new ChangeApplier();
        DocumentText current = LineEndingCodec.Split("Beans\nPeas\n");
        ChangeSet changes = Changes(Change(firstFrom, firstTo, "x"), Change(secondFrom, secondTo, "y"));

        // Act (When)
        DocumentText? result = applier.Apply(current, changes);

        // Assert (Then)
        Assert.IsNull(
            result,
            "A change set that does not fit the text should be refused.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds one change.
    /// </summary>
    /// <param name="from">Where the replaced range starts.</param>
    /// <param name="to">Where the replaced range ends.</param>
    /// <param name="inserted">The text inserted in its place.</param>
    /// <returns>The change.</returns>
    private static TextChange Change(int from, int to, string inserted)
    {
        return new TextChange
        {
            From = new TextPosition(from),
            To = new TextPosition(to),
            Inserted = new SessionText(inserted),
        };
    }

    /// <summary>
    /// Builds a change set.
    /// </summary>
    /// <param name="changes">The changes, in document order.</param>
    /// <returns>The change set.</returns>
    private static ChangeSet Changes(params TextChange[] changes)
    {
        return new ChangeSet { Changes = ImmutableArray.Create(changes) };
    }

    #endregion Private Methods
}
