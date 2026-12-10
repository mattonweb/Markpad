namespace Markpad.Adapter.Logging.Services;

using System;
using System.Text.RegularExpressions;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;

/// <summary>
/// Writes the user's home folder as <c>~</c> in what the log writes, since the folder's name is usually the user's own
/// and a log is attached to a public issue (PRD QUAL-4). Both separators are matched, for paths written as addresses,
/// and the folder must end where a name ends, so <c>C:\Users\sam</c> leaves <c>C:\Users\samuel</c> alone.
/// </summary>
internal sealed class PathScrubber
{
    /// <summary>
    /// Matches the home folder, or <see langword="null"/> when there is none to hide.
    /// </summary>
    private readonly Regex? _home;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PathScrubber"/> class.
    /// </summary>
    /// <param name="options">The logging options, with the home folder.</param>
    public PathScrubber(LoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._home = options.Home is { } home ? HomeMatcher(home) : null;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Writes the home folder as <c>~</c> wherever it appears.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, with the home folder hidden.</returns>
    public string Scrub(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return this._home is null ? text : this._home.Replace(text, "~");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds the pattern that matches the home folder with either separator, ignoring case on Windows, whose paths
    /// do.
    /// </summary>
    /// <param name="home">The home folder.</param>
    /// <returns>The pattern.</returns>
    private static Regex HomeMatcher(HomeFolder home)
    {
        string backslashes = Regex.Escape(home.Value.Replace('/', '\\'));
        string slashes = Regex.Escape(home.Value.Replace('\\', '/'));
        RegexOptions options = RegexOptions.CultureInvariant
            | (OperatingSystem.IsWindows() ? RegexOptions.IgnoreCase : RegexOptions.None);
        return new Regex($"(?:{backslashes}|{slashes})(?![\\w.-])", options, TimeSpan.FromSeconds(1));
    }

    #endregion Private Methods
}
