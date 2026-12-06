namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.IO;

/// <summary>
/// A fully qualified folder that holds one of the adapter's files: the app state or the settings.
/// </summary>
public readonly record struct StateFolder
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StateFolder"/> class.
    /// </summary>
    /// <param name="value">The folder's fully qualified path.</param>
    /// <exception cref="ArgumentException">The path is empty or not fully qualified.</exception>
    public StateFolder(string value)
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
