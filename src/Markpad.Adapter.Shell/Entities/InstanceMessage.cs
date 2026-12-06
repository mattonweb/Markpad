namespace Markpad.Adapter.Shell.Entities;

using System.Collections.Immutable;

/// <summary>
/// The JSON a later Markpad process sends the running instance over the pipe.
/// </summary>
internal sealed record InstanceMessage
{
    /// <summary>
    /// Gets the files to open, fully qualified where the sender could make them so. A message may leave it out.
    /// </summary>
    public ImmutableArray<string?> Paths { get; init; }
}
