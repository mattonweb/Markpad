namespace Markpad.Adapter.Logging.Contracts;

using System;
using System.IO;

/// <summary>
/// The user's home folder, which the log writes as <c>~</c>: its name is usually the user's own.
/// </summary>
public readonly record struct HomeFolder
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HomeFolder"/> class.
    /// </summary>
    /// <param name="value">The folder's fully qualified path.</param>
    /// <exception cref="ArgumentException">The path is empty or not fully qualified.</exception>
    public HomeFolder(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = Path.TrimEndingDirectorySeparator(value);
    }

    /// <summary>
    /// Gets the folder's fully qualified path, with no separator at its end.
    /// </summary>
    public string Value { get; }
}
