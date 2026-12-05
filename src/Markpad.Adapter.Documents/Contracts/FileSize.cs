namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// The size of a file on disk, in bytes.
/// </summary>
public readonly record struct FileSize
{
    /// <summary>
    /// The largest file Markpad opens: 10 MB (PRD OPEN-10). It is not a setting.
    /// </summary>
    public static readonly FileSize Limit = new FileSize(10 * 1024 * 1024);

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSize"/> class.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    public FileSize(long bytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);
        this.Bytes = bytes;
    }

    /// <summary>
    /// Gets the size in bytes.
    /// </summary>
    public long Bytes { get; }
}
