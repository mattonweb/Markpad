namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// Numbers the page's requests for spelling advice, so it opens its menu only with the answer to its newest one.
/// </summary>
internal readonly record struct SpellingRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SpellingRequest"/> class.
    /// </summary>
    /// <param name="value">The request's number, from 0.</param>
    public SpellingRequest(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the request's number.
    /// </summary>
    public int Value { get; }
}
