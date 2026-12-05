namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// The Windows code page number of a file's encoding: UTF-8, UTF-16 in either byte order, or a Windows ANSI code page
/// such as 1252.
/// </summary>
public readonly record struct CodePage
{
    /// <summary>
    /// UTF-8.
    /// </summary>
    public static readonly CodePage Utf8 = new CodePage(65001);

    /// <summary>
    /// UTF-16, little-endian.
    /// </summary>
    public static readonly CodePage Utf16LittleEndian = new CodePage(1200);

    /// <summary>
    /// UTF-16, big-endian.
    /// </summary>
    public static readonly CodePage Utf16BigEndian = new CodePage(1201);

    /// <summary>
    /// Initializes a new instance of the <see cref="CodePage"/> class.
    /// </summary>
    /// <param name="value">The code page number.</param>
    public CodePage(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the code page number.
    /// </summary>
    public int Value { get; }
}
