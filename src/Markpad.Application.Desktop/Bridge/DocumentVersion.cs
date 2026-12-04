namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// Counts what the host has sent a tab, so the page can tell a newer message from an older one.
/// </summary>
internal readonly record struct DocumentVersion
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentVersion"/> class.
    /// </summary>
    /// <param name="value">The version, from 0.</param>
    public DocumentVersion(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the version.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// Gives the version after this one.
    /// </summary>
    /// <returns>The next version.</returns>
    public DocumentVersion Next()
    {
        return new DocumentVersion(this.Value + 1);
    }
}
