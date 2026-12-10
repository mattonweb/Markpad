namespace Markpad.Test.Integration.Adapter.Logging;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Text;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Logging.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying how the log files behave in a real folder, where a user can open the log
/// while Markpad writes to it (PRD QUAL-4).
/// </summary>
[TestClass]
public sealed class LogFilesTests
{
    /// <summary>
    /// A morning at which the tests write.
    /// </summary>
    private static readonly DateTimeOffset Morning = new DateTimeOffset(2026, 12, 9, 9, 30, 5, TimeSpan.Zero);

    /// <summary>
    /// The test's temporary folder.
    /// </summary>
    private TemporaryFolder? _folder;

    /// <summary>
    /// The files under test, in the temporary folder.
    /// </summary>
    private LogFiles? _files;

    /// <summary>
    /// Creates the temporary folder and the files before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._folder = new TemporaryFolder();
        LoggingOptions options = new LoggingOptions { Folder = new LogFolder(this._folder.Combine("Logs")) };
        this._files = new LogFiles(new FileSystem(), options);
    }

    /// <summary>
    /// Deletes the temporary folder after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._folder?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that an entry is written while the user has the log open, as an editor that reads it does.
    /// </summary>
    [TestMethod]
    public void Append_WhileTheFileIsOpen_Writes()
    {
        // Arrange (Given)
        this._files!.Append("first\n", Morning);
        string path = this._folder!.Combine(@"Logs\markpad-20261209-093005.log");

        // Act (When)
        string read;
        using (FileStream open = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            this._files.Append("second\n", Morning.AddMinutes(1));
            using (StreamReader reader = new StreamReader(open, Encoding.UTF8))
            {
                read = reader.ReadToEnd();
            }
        }

        // Assert (Then)
        Assert.AreEqual(
            "first\nsecond\n",
            read,
            "The entry should be written while the file is open, and read through the open handle.");
    }

    /// <summary>
    /// Unit test to verify that a file from more than a week ago is deleted from a real folder.
    /// </summary>
    [TestMethod]
    public void Append_FileFromLastMonth_IsDeleted()
    {
        // Arrange (Given)
        string old = this._folder!.Combine(@"Logs\markpad-20261101-120000.log");
        Directory.CreateDirectory(this._folder.Combine("Logs"));
        File.WriteAllText(old, "last month\n");

        // Act (When)
        this._files!.Append("today\n", Morning);

        // Assert (Then)
        Assert.IsFalse(
            File.Exists(old),
            "Last month's file should be deleted.");
    }

    #endregion Public Methods
}
