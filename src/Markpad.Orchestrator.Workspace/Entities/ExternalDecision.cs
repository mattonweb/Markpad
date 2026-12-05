namespace Markpad.Orchestrator.Workspace.Entities;

using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// What the external-change table decided for a tab: its new session, and whether to tell the window.
/// </summary>
internal sealed record ExternalDecision
{
    /// <summary>
    /// Gets the session after the decision.
    /// </summary>
    required public DocumentSession Session { get; init; }

    /// <summary>
    /// Gets what to tell the window, or <see langword="null"/> when nothing it shows changed.
    /// </summary>
    public NoticeKind? Notice { get; init; }
}
