namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.IO;

/// <summary>
/// The full path of a text file, as the user opened it or as Markpad resolved it to its real location.
/// </summary>
public readonly record struct DocumentPath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentPath"/> class.
    /// </summary>
    /// <param name="value">The full path of the file.</param>
    public DocumentPath(string value)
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
