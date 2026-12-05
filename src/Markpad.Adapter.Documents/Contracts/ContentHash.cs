namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.Linq;

/// <summary>
/// The SHA-256 hash of a file's bytes, as 64 lowercase hexadecimal digits. Comparing hashes tells a real change on
/// disk from a timestamp-only touch and from Markpad's own save (PRD SAVE-6).
/// </summary>
public readonly record struct ContentHash
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContentHash"/> class.
    /// </summary>
    /// <param name="value">The hash as 64 lowercase hexadecimal digits.</param>
    public ContentHash(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length != 64 || !value.All(static c => char.IsAsciiHexDigitLower(c) || char.IsAsciiDigit(c)))
        {
            throw new ArgumentException("A content hash is 64 lowercase hexadecimal digits.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the hash as 64 lowercase hexadecimal digits.
    /// </summary>
    public string Value { get; }
}
