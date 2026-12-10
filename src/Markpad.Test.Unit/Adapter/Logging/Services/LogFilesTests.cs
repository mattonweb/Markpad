namespace Markpad.Test.Unit.Adapter.Logging.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Logging.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="LogFiles"/> names, rolls and deletes the log files, so they never
/// take more than 2.5 MB (PRD QUAL-4).
/// </summary>
[TestClass]
public sealed class LogFilesTests
{
    /// <summary>
    /// The invented user's log folder.
    /// </summary>
    private const string Folder = @"C:\Users\gardener\AppData\Local\Markpad\Logs";

    /// <summary>
    /// The options, naming the folder.
    /// </summary>
    private static readonly LoggingOptions Options = new LoggingOptions { Folder = new LogFolder(Folder) };

    /// <summary>
    /// A morning, in local time with no offset, at which the tests write.
    /// </summary>
    private static readonly DateTimeOffset Morning = new DateTimeOffset(2026, 12, 9, 9, 30, 5, TimeSpan.Zero);

    /// <summary>
    /// The fake file system the files are written to.
    /// </summary>
    private MockFileSystem? _fileSystem;

    #region Public Methods

    /// <summary>
    /// Makes an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
    }

    /// <summary>
    /// Unit test to verify that the first entry creates the folder and a file named for the time it was started.
    /// </summary>
    [TestMethod]
    public void Append_FirstEntry_StartsAFileNamedForTheTime()
    {
        // Arrange (Given)
        LogFiles files = new LogFiles(this._fileSystem!, Options);

        // Act (When)
        files.Append("started\n", Morning);

        // Assert (Then)
        Assert.AreEqual(
            "started\n",
            this._fileSystem!.File.ReadAllText(Folder + @"\markpad-20261209-093005.log"),
            "The entry should be in a file named for the day and time.");
    }

    /// <summary>
    /// Unit test to verify that entries later the same day go in the same file.
    /// </summary>
    [TestMethod]
    public void Append_SameDay_AddsToTheSameFile()
    {
        // Arrange (Given)
        LogFiles files = new LogFiles(this._fileSystem!, Options);
        files.Append("first\n", Morning);

        // Act (When)
        files.Append("second\n", Morning.AddHours(8));

        // Assert (Then)
        Assert.AreEqual(
            "first\nsecond\n",
            this._fileSystem!.File.ReadAllText(Folder + @"\markpad-20261209-093005.log"),
            "Both entries should be in the day's file.");
    }

    /// <summary>
    /// Unit test to verify that the first entry after midnight starts a new file.
    /// </summary>
    [TestMethod]
    public void Append_NewDay_StartsANewFile()
    {
        // Arrange (Given)
        LogFiles files = new LogFiles(this._fileSystem!, Options);
        files.Append("first\n", Morning);

        // Act (When)
        files.Append("second\n", Morning.AddDays(1));

        // Assert (Then)
        Assert.AreEqual(
            "second\n",
            this._fileSystem!.File.ReadAllText(Folder + @"\markpad-20261210-093005.log"),
            "The next day's entry should start the next day's file.");
    }

    /// <summary>
    /// Unit test to verify that a later run the same day adds to that day's file while it has room.
    /// </summary>
    [TestMethod]
    public void Append_TodaysFileHasRoom_ContinuesIt()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(Folder + @"\markpad-20261209-080000.log", new MockFileData("earlier\n"));
        LogFiles files = new LogFiles(this._fileSystem, Options);

        // Act (When)
        files.Append("later\n", Morning);

        // Assert (Then)
        Assert.AreEqual(
            "earlier\nlater\n",
            this._fileSystem.File.ReadAllText(Folder + @"\markpad-20261209-080000.log"),
            "The run should continue the day's file.");
        Assert.HasCount(
            1,
            this._fileSystem.Directory.GetFiles(Folder),
            "No second file should be started.");
    }

    /// <summary>
    /// Unit test to verify that an entry that would take the file past 512 KB starts a new file.
    /// </summary>
    [TestMethod]
    public void Append_FileWouldPassItsSize_StartsANewFile()
    {
        // Arrange (Given)
        string full = new string('x', (int)LogFiles.MostBytesPerFile - 10);
        this._fileSystem!.AddFile(Folder + @"\markpad-20261209-080000.log", new MockFileData(full));
        LogFiles files = new LogFiles(this._fileSystem, Options);

        // Act (When)
        files.Append("this entry is too long for the room left\n", Morning);

        // Assert (Then)
        Assert.AreEqual(
            LogFiles.MostBytesPerFile - 10,
            this._fileSystem.FileInfo.New(Folder + @"\markpad-20261209-080000.log").Length,
            "The full file should not grow.");
        Assert.AreEqual(
            "this entry is too long for the room left\n",
            this._fileSystem.File.ReadAllText(Folder + @"\markpad-20261209-093005.log"),
            "The entry should start a new file.");
    }

    /// <summary>
    /// Unit test to verify that starting a file deletes those from more than seven days ago and keeps the rest.
    /// </summary>
    [TestMethod]
    public void Append_FilesOlderThanAWeek_AreDeleted()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(Folder + @"\markpad-20261202-120000.log", new MockFileData("eight days\n"));
        this._fileSystem.AddFile(Folder + @"\markpad-20261203-120000.log", new MockFileData("seven days\n"));
        LogFiles files = new LogFiles(this._fileSystem, Options);

        // Act (When)
        files.Append("today\n", Morning);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "markpad-20261203-120000.log", "markpad-20261209-093005.log" },
            this.Names(),
            "Only the file from eight days ago should be deleted.");
    }

    /// <summary>
    /// Unit test to verify that starting a file deletes the oldest until the rest, with room for the new one to fill,
    /// fit in 2.5 MB.
    /// </summary>
    [TestMethod]
    public void Append_FilesPastTheTotal_DeletesTheOldest()
    {
        // Arrange (Given)
        string full = new string('x', (int)LogFiles.MostBytesPerFile);
        for (int day = 3; day <= 8; day++)
        {
            string name = $@"\markpad-202612{day:00}-120000.log";
            this._fileSystem!.AddFile(Folder + name, new MockFileData(full));
        }

        LogFiles files = new LogFiles(this._fileSystem!, Options);

        // Act (When)
        files.Append("today\n", Morning);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[]
            {
                "markpad-20261205-120000.log",
                "markpad-20261206-120000.log",
                "markpad-20261207-120000.log",
                "markpad-20261208-120000.log",
                "markpad-20261209-093005.log",
            },
            this.Names(),
            "The two oldest should be deleted, so four full files and today's, once full, fit in 2.5 MB.");
    }

    /// <summary>
    /// Unit test to verify that files in the folder that are not log files are never deleted.
    /// </summary>
    [TestMethod]
    public void Append_OtherFiles_AreLeftAlone()
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(Folder + @"\notes.txt", new MockFileData("the user's own file\n"));
        this._fileSystem.AddFile(Folder + @"\markpad-old.log", new MockFileData("not named by Markpad\n"));
        LogFiles files = new LogFiles(this._fileSystem, Options);

        // Act (When)
        files.Append("today\n", Morning.AddDays(30));

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "markpad-20270108-093005.log", "markpad-old.log", "notes.txt" },
            this.Names(),
            "Files Markpad did not name should stay.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Lists the names of the files in the log folder.
    /// </summary>
    /// <returns>The names, in order.</returns>
    private string[] Names()
    {
        return this._fileSystem!.Directory.GetFiles(Folder)
            .Select(path => this._fileSystem.Path.GetFileName(path))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    #endregion Private Methods
}
