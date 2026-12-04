namespace Markpad.Adapter.Markdown.Contracts;

using System;
using System.Linq;

/// <summary>
/// An opaque name for one version of one image file: a hash of its full path, its last-write time and its length.
/// A changed file gets a new token, so the browser never shows a cached copy of the old image.
/// </summary>
public readonly record struct ImageToken
{
    /// <summary>
    /// The number of hexadecimal digits in a token.
    /// </summary>
    public const int Length = 32;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageToken"/> class.
    /// </summary>
    /// <param name="value">The token: <see cref="Length"/> lowercase hexadecimal digits.</param>
    public ImageToken(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length != Length || !value.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException("A token is 32 lowercase hexadecimal digits.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the token: <see cref="Length"/> lowercase hexadecimal digits.
    /// </summary>
    public string Value { get; }
}
