namespace Markpad.Adapter.Logging.Services;

using System;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;

/// <summary>
/// The log folder's files, which never take more than 2.5 MB however long Markpad runs (PRD QUAL-4). Each file is
/// named for the local time it was started, <c>markpad-20261209-143005.log</c>, and holds one day at most 512 KB; past
/// either, the next entry starts a new file. Starting one deletes files older than seven days, then the oldest until
/// those left and the new file, when full, fit in 2.5 MB. Files with other names are never touched. Not thread-safe:
/// the writer calls it under its lock.
/// </summary>
internal sealed class LogFiles
{
    /// <summary>
    /// The most one file holds before the next entry starts a new one.
    /// </summary>
    public const long MostBytesPerFile = 512 * 1024;

    /// <summary>
    /// The most the folder's log files hold together.
    /// </summary>
    public const long MostBytesInAll = 2560 * 1024;

    /// <summary>
    /// The days a file is kept, counting today.
    /// </summary>
    public const int DaysKept = 7;

    /// <summary>
    /// The text's encoding: UTF-8 with no byte-order mark.
    /// </summary>
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Matches a log file's name, with the day it was started in its first group.
    /// </summary>
    private static readonly Regex LogName = new Regex(
        @"^markpad-(\d{8})-\d{6}\.log$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// The file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// The folder the files are in.
    /// </summary>
    private readonly LogFolder _folder;

    /// <summary>
    /// The name of the file entries are added to, or <see langword="null"/> before the first entry. The one field
    /// that changes: it moves to a new file each day and each time a file is full.
    /// </summary>
    private string? _current;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LogFiles"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="options">The logging options, with the folder.</param>
    public LogFiles(IFileSystem fileSystem, LoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        this._fileSystem = fileSystem;
        this._folder = options.Folder;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Adds text to the end of the current file, starting a new file first when the day has changed or the text would
    /// take the current one past its size.
    /// </summary>
    /// <param name="text">The text, one or more whole entries.</param>
    /// <param name="now">The local time it is written at.</param>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder or the file may not be written.</exception>
    public void Append(string text, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(text);
        byte[] bytes = Utf8.GetBytes(text);
        if (this._current is null || DayOf(this._current) != DayStamp(now))
        {
            this.Start(now, continueToday: true);
        }

        if (!this.TryAppend(bytes))
        {
            this.Start(now, continueToday: false);
            this.TryAppend(bytes);
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a day as a file name writes it.
    /// </summary>
    /// <param name="time">A local time in the day.</param>
    /// <returns>The day, as <c>yyyyMMdd</c>, which sorts in time order.</returns>
    private static string DayStamp(DateTimeOffset time)
    {
        return time.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Names a log file for the time it is started.
    /// </summary>
    /// <param name="time">The local time.</param>
    /// <returns>The name, which sorts in time order.</returns>
    private static string NameFor(DateTimeOffset time)
    {
        return "markpad-" + time.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".log";
    }

    /// <summary>
    /// Gets the day a log file was started, from its name.
    /// </summary>
    /// <param name="name">The file's name, which matches <see cref="LogName"/>.</param>
    /// <returns>The day, as <c>yyyyMMdd</c>.</returns>
    private static string DayOf(string name)
    {
        return LogName.Match(name).Groups[1].Value;
    }

    /// <summary>
    /// Moves to the file entries are added to: today's newest when it has room and <paramref name="continueToday"/>
    /// allows, otherwise a new one; then deletes what the limits leave no room for.
    /// </summary>
    /// <param name="now">The local time.</param>
    /// <param name="continueToday">Whether today's newest file may be added to.</param>
    private void Start(DateTimeOffset now, bool continueToday)
    {
        this._fileSystem.Directory.CreateDirectory(this._folder.Value);
        string[] names = this.ListNewestFirst();
        string? newest = names.FirstOrDefault();
        bool hasRoom = newest is not null
            && DayOf(newest) == DayStamp(now)
            && this._fileSystem.FileInfo.New(this.PathOf(newest)).Length < MostBytesPerFile;
        this._current = continueToday && hasRoom ? newest : this.NewName(now);
        this.Prune(names, now);
    }

    /// <summary>
    /// Deletes the files older than <see cref="DaysKept"/> days, then the oldest until the rest, with room for the
    /// current file to fill, fit in <see cref="MostBytesInAll"/>. A file that cannot be deleted, being open elsewhere,
    /// is left for the next time.
    /// </summary>
    /// <param name="newestFirst">The log files' names, newest first.</param>
    /// <param name="now">The local time.</param>
    private void Prune(string[] newestFirst, DateTimeOffset now)
    {
        string oldestKept = DayStamp(now.AddDays(1 - DaysKept));
        long kept = MostBytesPerFile;
        bool full = false;
        foreach (string name in newestFirst.Where(name => name != this._current))
        {
            long length = this._fileSystem.FileInfo.New(this.PathOf(name)).Length;
            full = full || string.CompareOrdinal(DayOf(name), oldestKept) < 0 || kept + length > MostBytesInAll;
            kept += full ? 0 : length;
            if (full)
            {
                this.TryDelete(name);
            }
        }
    }

    /// <summary>
    /// Deletes a file, unless it is open elsewhere or may not be deleted.
    /// </summary>
    /// <param name="name">The file's name.</param>
    private void TryDelete(string name)
    {
        try
        {
            this._fileSystem.File.Delete(this.PathOf(name));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for the next file to start; the limits allow for it.
        }
    }

    /// <summary>
    /// Adds bytes to the end of the current file, unless they would take a file with entries in it past its size.
    /// An empty file takes them whatever their size, so an entry is never lost for being large; the writer cuts each
    /// entry well under the size. The file is shared, so a second Markpad, where there is no single instance, can
    /// write to it too, and the user can read it while Markpad runs.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns><see langword="true"/> when they were written.</returns>
    private bool TryAppend(byte[] bytes)
    {
        string path = this.PathOf(this._current ?? string.Empty);
        using (Stream stream = this._fileSystem.FileStream.New(
            path,
            FileMode.Append,
            FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete))
        {
            if (stream.Length > 0 && stream.Length + bytes.Length > MostBytesPerFile)
            {
                return false;
            }

            stream.Write(bytes);
        }

        return true;
    }

    /// <summary>
    /// Lists the folder's log files, ignoring every other file in it.
    /// </summary>
    /// <returns>Their names, newest first.</returns>
    private string[] ListNewestFirst()
    {
        return this._fileSystem.Directory.EnumerateFiles(this._folder.Value)
            .Select(path => this._fileSystem.Path.GetFileName(path))
            .Where(static name => LogName.IsMatch(name))
            .OrderDescending(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Names a new file for the time it is started, a second later for each name already taken.
    /// </summary>
    /// <param name="now">The local time.</param>
    /// <returns>The name.</returns>
    private string NewName(DateTimeOffset now)
    {
        DateTimeOffset stamp = now;
        string name = NameFor(stamp);
        while (this._fileSystem.File.Exists(this.PathOf(name)))
        {
            stamp = stamp.AddSeconds(1);
            name = NameFor(stamp);
        }

        return name;
    }

    /// <summary>
    /// Gets a log file's path.
    /// </summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The path.</returns>
    private string PathOf(string name)
    {
        return this._fileSystem.Path.Combine(this._folder.Value, name);
    }

    #endregion Private Methods
}
