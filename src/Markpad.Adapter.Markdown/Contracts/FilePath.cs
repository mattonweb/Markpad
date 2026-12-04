namespace Markpad.Adapter.Markdown.Contracts;

using System;
using System.IO;

/// <summary>
/// The full path of a file a document refers to, after resolving it against the document's folder.
/// </summary>
public readonly record struct FilePath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FilePath"/> class.
    /// </summary>
    /// <param name="value">The full path of the file.</param>
    public FilePath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the full path of the file.
    /// </summary>
    public string Value { get; }
}
