namespace Markpad.Test.Unit.Adapter.Logging.Services;

using System;
using System.IO;
using Markpad.Adapter.Logging.Entities;
using Markpad.Adapter.Logging.Services;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="RepeatFilter"/> keeps an error in a loop from filling the log.
/// </summary>
[TestClass]
public sealed class RepeatFilterTests
{
    /// <summary>
    /// When the first entry is written.
    /// </summary>
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 12, 9, 9, 30, 0, TimeSpan.Zero);

    #region Public Methods

    /// <summary>
    /// Unit test to verify that an entry seen for the first time is written.
    /// </summary>
    [TestMethod]
    public void Admit_FirstEntry_IsWritten()
    {
        // Arrange (Given)
        RepeatFilter filter = new RepeatFilter();

        // Act (When)
        RepeatDecision decision = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start);

        // Assert (Then)
        Assert.IsTrue(
            decision.WritesEntry,
            "A new entry should be written.");
        Assert.IsEmpty(
            decision.Closed,
            "No count should have closed.");
    }

    /// <summary>
    /// Unit test to verify that the same entry within the minute is only counted, even with other values in its
    /// placeholders.
    /// </summary>
    [TestMethod]
    public void Admit_RepeatWithinTheMinute_IsCounted()
    {
        // Arrange (Given)
        RepeatFilter filter = new RepeatFilter();
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start);

        // Act (When)
        RepeatDecision decision = filter.Admit(SaveFailed("seeds.md", LogLevel.Warning), Start.AddSeconds(30));

        // Assert (Then)
        Assert.IsFalse(
            decision.WritesEntry,
            "The same message from the same class should be counted, not written.");
    }

    /// <summary>
    /// Unit test to verify that a different entry is written while another is being counted.
    /// </summary>
    [TestMethod]
    public void Admit_DifferentEntry_IsWritten()
    {
        // Arrange (Given)
        RepeatFilter filter = new RepeatFilter();
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start);
        LogEntry other = SaveFailed("plan.md", LogLevel.Error);

        // Act (When)
        RepeatDecision decision = filter.Admit(other, Start.AddSeconds(1));

        // Assert (Then)
        Assert.IsTrue(
            decision.WritesEntry,
            "An entry at another level should be written.");
    }

    /// <summary>
    /// Unit test to verify that once the minute is over, the count is closed and the entry is written again.
    /// </summary>
    [TestMethod]
    public void Admit_AfterTheMinute_ClosesTheCountAndWritesAgain()
    {
        // Arrange (Given)
        RepeatFilter filter = new RepeatFilter();
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start);
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start.AddSeconds(10));
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start.AddSeconds(20));

        // Act (When)
        RepeatDecision decision = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start.Add(RepeatFilter.Window));

        // Assert (Then)
        Assert.HasCount(
            1,
            decision.Closed,
            "The minute's count should close.");
        Assert.AreEqual(
            2,
            decision.Closed[0].Repeats,
            "The count should hold the two repeats.");
        Assert.IsTrue(
            decision.WritesEntry,
            "The entry should be written again after the minute.");
    }

    /// <summary>
    /// Unit test to verify that closing every count as Markpad quits returns only those with repeats in them.
    /// </summary>
    [TestMethod]
    public void CloseAll_SomeWithRepeats_ReturnsThoseWithRepeats()
    {
        // Arrange (Given)
        RepeatFilter filter = new RepeatFilter();
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start);
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Warning), Start.AddSeconds(1));
        _ = filter.Admit(SaveFailed("plan.md", LogLevel.Error), Start.AddSeconds(2));

        // Act (When)
        RepeatWindow[] closed = [.. filter.CloseAll()];

        // Assert (Then)
        Assert.HasCount(
            1,
            closed,
            "Only the count with a repeat should be returned.");
        Assert.AreEqual(
            1,
            closed[0].Repeats,
            "It should hold its one repeat.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds the entry a failed save logs.
    /// </summary>
    /// <param name="file">The invented file's name.</param>
    /// <param name="level">The level it is logged at.</param>
    /// <returns>The entry.</returns>
    private static LogEntry SaveFailed(string file, LogLevel level)
    {
        return new LogEntry
        {
            Level = level,
            Category = "Markpad.Adapter.Documents.Services.DocumentStore",
            Template = "Could not save {Path}.",
            Message = $"Could not save C:\\garden\\{file}.",
            Exception = new IOException("The disk is full."),
        };
    }

    #endregion Private Methods
}
