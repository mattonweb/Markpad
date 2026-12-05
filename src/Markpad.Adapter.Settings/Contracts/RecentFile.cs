namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.IO;

/// <summary>
/// A file the user opened or saved recently, by its fully qualified path (PRD OPEN-5).
/// </summary>
public readonly record struct RecentFile
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecentFile"/> class.
    /// </summary>
    /// <param name="value">The file's fully qualified path.</param>
    /// <exception cref="ArgumentException">The path is empty or not fully qualified.</exception>
    public RecentFile(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the file's fully qualified path.
    /// </summary>
    public string Value { get; }
}
