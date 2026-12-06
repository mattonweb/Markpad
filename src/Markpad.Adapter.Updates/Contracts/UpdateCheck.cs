namespace Markpad.Adapter.Updates.Contracts;

/// <summary>
/// What a check for updates found.
/// </summary>
public sealed record UpdateCheck
{
    /// <summary>
    /// Gets what the check found.
    /// </summary>
    required public UpdateStatus Status { get; init; }

    /// <summary>
    /// Gets the version: the one ready to install, or the running one when Markpad is up to date; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public ReleaseVersion? Version { get; init; }
}
