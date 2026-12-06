namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.Collections.Immutable;

/// <summary>
/// What another Markpad process asked the running instance to do: open its files, or, with none, come to the front.
/// </summary>
public sealed class InstanceRequestEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InstanceRequestEventArgs"/> class.
    /// </summary>
    /// <param name="paths">The files to open, in the order named.</param>
    public InstanceRequestEventArgs(ImmutableArray<RequestedPath> paths)
    {
        this.Paths = paths.IsDefault ? [] : paths;
    }

    /// <summary>
    /// Gets the files to open, in the order named; empty when the other process named none.
    /// </summary>
    public ImmutableArray<RequestedPath> Paths { get; }
}
