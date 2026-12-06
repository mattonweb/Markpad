namespace Markpad.Adapter.Updates.Contracts;

using System;

/// <summary>
/// A release's version, as Velopack writes it, such as <c>2026.1205.1</c>. A version whose month starts with a zero
/// shows without it, as <c>2026.116.1</c> for the tag <c>2026.0116.1</c>; both name the same release.
/// </summary>
public readonly record struct ReleaseVersion
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReleaseVersion"/> class.
    /// </summary>
    /// <param name="value">The version.</param>
    /// <exception cref="ArgumentException">The version is empty.</exception>
    public ReleaseVersion(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the version.
    /// </summary>
    public string Value { get; }
}
