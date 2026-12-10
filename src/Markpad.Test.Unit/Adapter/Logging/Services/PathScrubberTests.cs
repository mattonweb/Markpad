namespace Markpad.Test.Unit.Adapter.Logging.Services;

using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Logging.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="PathScrubber"/> keeps the user's home folder, usually their name,
/// out of the log.
/// </summary>
[TestClass]
public sealed class PathScrubberTests
{
    /// <summary>
    /// The options, with the invented user's home folder.
    /// </summary>
    private static readonly LoggingOptions Options = new LoggingOptions
    {
        Folder = new LogFolder(@"C:\Users\gardener\AppData\Local\Markpad\Logs"),
        Home = new HomeFolder(@"C:\Users\gardener\"),
    };

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a path in the home folder is written from <c>~</c>.
    /// </summary>
    [TestMethod]
    public void Scrub_PathInTheHomeFolder_WritesTilde()
    {
        // Arrange (Given)
        PathScrubber scrubber = new PathScrubber(Options);

        // Act (When)
        string scrubbed = scrubber.Scrub(@"Could not save C:\Users\gardener\notes\plan.md.");

        // Assert (Then)
        Assert.AreEqual(
            @"Could not save ~\notes\plan.md.",
            scrubbed,
            "The home folder should be written as ~.");
    }

    /// <summary>
    /// Unit test to verify that the home folder is found with forward slashes too, as an address writes it.
    /// </summary>
    [TestMethod]
    public void Scrub_ForwardSlashes_WritesTilde()
    {
        // Arrange (Given)
        PathScrubber scrubber = new PathScrubber(Options);

        // Act (When)
        string scrubbed = scrubber.Scrub("file:///C:/Users/gardener/notes/plan.md");

        // Assert (Then)
        Assert.AreEqual(
            "file:///~/notes/plan.md",
            scrubbed,
            "The home folder should be written as ~ in an address.");
    }

    /// <summary>
    /// Unit test to verify that a folder whose name only starts with the home folder's is left alone.
    /// </summary>
    [TestMethod]
    public void Scrub_LongerFolderName_IsLeftAlone()
    {
        // Arrange (Given)
        PathScrubber scrubber = new PathScrubber(Options);

        // Act (When)
        string scrubbed = scrubber.Scrub(@"C:\Users\gardeners\plan.md");

        // Assert (Then)
        Assert.AreEqual(
            @"C:\Users\gardeners\plan.md",
            scrubbed,
            "Another user's folder should not be changed.");
    }

    /// <summary>
    /// Unit test to verify that with no home folder the text is written as it is.
    /// </summary>
    [TestMethod]
    public void Scrub_NoHomeFolder_LeavesTheText()
    {
        // Arrange (Given)
        PathScrubber scrubber = new PathScrubber(new LoggingOptions { Folder = Options.Folder });

        // Act (When)
        string scrubbed = scrubber.Scrub(@"C:\Users\gardener\plan.md");

        // Assert (Then)
        Assert.AreEqual(
            @"C:\Users\gardener\plan.md",
            scrubbed,
            "Nothing should be changed.");
    }

    #endregion Public Methods
}
