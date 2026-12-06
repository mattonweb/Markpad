namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.IO;

/// <summary>
/// The fully qualified path of Markpad's program, which Windows starts to open a file.
/// </summary>
public readonly record struct ExecutablePath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExecutablePath"/> class.
    /// </summary>
    /// <param name="value">The program's fully qualified path.</param>
    /// <exception cref="ArgumentException">
    /// The path is empty, not fully qualified, or holds a quotation mark.
    /// </exception>
    public ExecutablePath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!Path.IsPathFullyQualified(value) || value.Contains('"', StringComparison.Ordinal))
        {
            throw new ArgumentException("The path must be fully qualified.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the program's fully qualified path.
    /// </summary>
    public string Value { get; }
}
