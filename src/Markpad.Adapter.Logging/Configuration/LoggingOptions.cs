namespace Markpad.Adapter.Logging.Configuration;

using Markpad.Adapter.Logging.Contracts;

/// <summary>
/// Where the logging adapter writes its files, and what it keeps out of them.
/// </summary>
public sealed record LoggingOptions
{
    /// <summary>
    /// Gets the folder the log files are written to: <c>%LOCALAPPDATA%\Markpad\Logs</c> in the application, which
    /// Windows does not roam or sync.
    /// </summary>
    required public LogFolder Folder { get; init; }

    /// <summary>
    /// Gets the user's home folder, which every entry writes as <c>~</c>; <see langword="null"/> to write paths as
    /// they are.
    /// </summary>
    public HomeFolder? Home { get; init; }
}
