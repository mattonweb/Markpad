namespace Markpad.Test.Unit.Adapter.Logging.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Markpad.Adapter.Logging;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Logging.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying what <see cref="LogWriter"/> writes for what a class logs, through the adapter's
/// registration, as the app uses it (PRD QUAL-4).
/// </summary>
[TestClass]
public sealed class LogWriterTests
{
    /// <summary>
    /// The invented user's log folder.
    /// </summary>
    private const string Folder = @"C:\Users\gardener\AppData\Local\Markpad\Logs";

    /// <summary>
    /// The file the morning's entries go in.
    /// </summary>
    private const string MorningFile = Folder + @"\markpad-20261209-093005.log";

    /// <summary>
    /// The start of each line the tests log at the morning's time.
    /// </summary>
    private const string MorningLine =
        "2026-12-09 09:30:05.000 +00:00 [{0}] Markpad.Test.Unit.Adapter.Logging.Services.LogWriterTests: ";

    /// <summary>
    /// The fake file system the files are written to.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The clock, in local time with no offset.
    /// </summary>
    private FakeTimeProvider? _clock;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The logger under test.
    /// </summary>
    private ILogger<LogWriterTests>? _logger;

    #region Public Methods

    /// <summary>
    /// Registers the adapter over an empty fake file system and a fixed clock before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 9, 9, 30, 5, TimeSpan.Zero));
        this._clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<IFileSystem>(this._fileSystem);
        services.AddSingleton<TimeProvider>(this._clock);
        services.AddLoggingAdapter(new LoggingOptions
        {
            Folder = new LogFolder(Folder),
            Home = new HomeFolder(@"C:\Users\gardener"),
        });
        this._provider = services.BuildServiceProvider();
        this._logger = this._provider.GetRequiredService<ILogger<LogWriterTests>>();
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    /// <summary>
    /// Unit test to verify that an entry is one line with its local time, level, class and message.
    /// </summary>
    [TestMethod]
    public void LogInformation_Message_WritesOneLine()
    {
        // Arrange (Given)
        ILogger logger = this._logger!;

        // Act (When)
        logger.LogInformation("Markpad {Version} started.", "2026.1209.1");

        // Assert (Then)
        Assert.AreEqual(
            Line("INF", "Markpad 2026.1209.1 started."),
            this._fileSystem!.File.ReadAllText(MorningFile),
            "The entry should be one line.");
    }

    /// <summary>
    /// Unit test to verify that debug entries are never written.
    /// </summary>
    [TestMethod]
    public void LogDebug_Message_WritesNothing()
    {
        // Arrange (Given)
        ILogger logger = this._logger!;

        // Act (When)
        logger.LogDebug("Rendered a page.");

        // Assert (Then)
        Assert.IsFalse(
            this._fileSystem!.Directory.Exists(Folder),
            "Nothing should be written, not even the folder.");
    }

    /// <summary>
    /// Unit test to verify that an exception's lines are indented under the entry, with the home folder written as
    /// <c>~</c> in both.
    /// </summary>
    [TestMethod]
    public void LogWarning_WithException_IndentsItAndHidesTheHomeFolder()
    {
        // Arrange (Given)
        ILogger logger = this._logger!;
        IOException exception = new IOException(@"C:\Users\gardener\plan.md is locked.");

        // Act (When)
        logger.LogWarning(exception, "Could not save {Path}.", @"C:\Users\gardener\plan.md");

        // Assert (Then)
        Assert.AreEqual(
            Line("WRN", @"Could not save ~\plan.md.").TrimEnd() + Environment.NewLine
                + @"    System.IO.IOException: ~\plan.md is locked." + Environment.NewLine,
            this._fileSystem!.File.ReadAllText(MorningFile),
            "The exception should follow, indented, and neither should name the user's folder.");
    }

    /// <summary>
    /// Unit test to verify that a very long entry is cut.
    /// </summary>
    [TestMethod]
    public void LogError_VeryLongMessage_IsCut()
    {
        // Arrange (Given)
        ILogger logger = this._logger!;
        string message = new string('x', 20_000);

        // Act (When)
        logger.LogError("{Message}", message);

        // Assert (Then)
        string written = this._fileSystem!.File.ReadAllText(MorningFile);
        Assert.IsTrue(
            written.Length < LogWriter.MostCharactersPerEntry + 100,
            $"The entry should be cut near {LogWriter.MostCharactersPerEntry} characters, not {written.Length}.");
        StringAssert.EndsWith(
            written,
            "    (the rest of this entry was cut)" + Environment.NewLine,
            "The entry should say it was cut.");
    }

    /// <summary>
    /// Unit test to verify that an entry repeated within the minute is written once, with a line at the quit that
    /// says how many times it repeated.
    /// </summary>
    [TestMethod]
    public void LogWarning_RepeatedThenQuit_WritesOnceAndCounts()
    {
        // Arrange (Given)
        ILogger logger = this._logger!;
        logger.LogWarning("Could not save {Path}.", @"D:\garden\plan.md");
        logger.LogWarning("Could not save {Path}.", @"D:\garden\plan.md");
        logger.LogWarning("Could not save {Path}.", @"D:\garden\plan.md");

        // Act (When)
        this._provider!.Dispose();

        // Assert (Then)
        Assert.AreEqual(
            Line("WRN", @"Could not save D:\garden\plan.md.")
                + Line("WRN", @"Repeated 2 more times in the minute after 09:30:05: Could not save D:\garden\plan.md."),
            this._fileSystem!.File.ReadAllText(MorningFile),
            "The entry should be written once, then counted.");
    }

    /// <summary>
    /// Unit test to verify that when the folder cannot be written, logging stops quietly and the caller carries on.
    /// </summary>
    [TestMethod]
    public void LogError_FolderCannotBeMade_StopsQuietly()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(Folder, new MockFileData("a file where the folder should be"));
        ILogger logger = this._logger!;

        // Act (When)
        logger.LogError("Something failed.");
        logger.LogError("Something else failed.");

        // Assert (Then)
        Assert.IsTrue(
            this._fileSystem.File.Exists(Folder),
            "The file in the folder's place should be left as it was.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a line as the tests' logger writes it at the morning's time.
    /// </summary>
    /// <param name="level">The level's three-letter name.</param>
    /// <param name="message">The message.</param>
    /// <returns>The line, with its line break.</returns>
    private static string Line(string level, string message)
    {
        return MorningLine.Replace("{0}", level, StringComparison.Ordinal) + message + Environment.NewLine;
    }

    #endregion Private Methods
}
