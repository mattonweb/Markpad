namespace Markpad.Adapter.Markdown.Contracts;

using System;
using System.IO;

/// <summary>
/// Where a document is on disk: the full path of its file. Relative links and images resolve against its folder.
/// </summary>
public readonly record struct DocumentLocation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentLocation"/> class.
    /// </summary>
    /// <param name="value">The full path of the document's file.</param>
    public DocumentLocation(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the full path of the document's file.
    /// </summary>
    public string Value { get; }
}
