namespace Markpad.Adapter.Markdown.Contracts;

using System;
using System.IO;

/// <summary>
/// The full path of a folder, such as a vault's attachment folder.
/// </summary>
public readonly record struct FolderLocation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FolderLocation"/> class.
    /// </summary>
    /// <param name="value">The folder's full path.</param>
    public FolderLocation(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the folder's full path.
    /// </summary>
    public string Value { get; }
}
