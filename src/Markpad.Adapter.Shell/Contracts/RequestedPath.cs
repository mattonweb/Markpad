namespace Markpad.Adapter.Shell.Contracts;

using System;

/// <summary>
/// A file another Markpad process was started to open, as its command line named it, made fully qualified from that
/// process's folder when it could be.
/// </summary>
public readonly record struct RequestedPath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RequestedPath"/> class.
    /// </summary>
    /// <param name="value">The path.</param>
    /// <exception cref="ArgumentException">The path is empty.</exception>
    public RequestedPath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the path.
    /// </summary>
    public string Value { get; }
}
