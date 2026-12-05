namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.IO;

/// <summary>
/// The full path of a folder.
/// </summary>
public readonly record struct FolderPath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FolderPath"/> class.
    /// </summary>
    /// <param name="value">The full path of the folder.</param>
    public FolderPath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the full path of the folder.
    /// </summary>
    public string Value { get; }
}
