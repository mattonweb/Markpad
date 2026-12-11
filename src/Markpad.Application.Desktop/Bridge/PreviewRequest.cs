namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// Numbers the page's requests for link previews, so it shows only the answer to its newest one.
/// </summary>
internal readonly record struct PreviewRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PreviewRequest"/> class.
    /// </summary>
    /// <param name="value">The request's number, from 0.</param>
    public PreviewRequest(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the request's number.
    /// </summary>
    public int Value { get; }
}
