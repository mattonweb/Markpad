namespace Markpad.Adapter.Logging.Contracts;

using System;
using System.IO;

/// <summary>
/// The fully qualified folder Markpad's log files are written to.
/// </summary>
public readonly record struct LogFolder
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LogFolder"/> class.
    /// </summary>
    /// <param name="value">The folder's fully qualified path.</param>
    /// <exception cref="ArgumentException">The path is empty or not fully qualified.</exception>
    public LogFolder(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the folder's fully qualified path.
    /// </summary>
    public string Value { get; }
}
