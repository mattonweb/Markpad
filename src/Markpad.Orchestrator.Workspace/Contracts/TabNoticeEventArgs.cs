namespace Markpad.Orchestrator.Workspace.Contracts;

using System;

/// <summary>
/// Tells the window about a decision the workspace made on its own, after another program changed a file.
/// </summary>
public sealed class TabNoticeEventArgs : EventArgs
{
    /// <summary>
    /// Gets what was decided.
    /// </summary>
    required public NoticeKind Kind { get; init; }

    /// <summary>
    /// Gets the tab after the decision.
    /// </summary>
    required public TabSnapshot Tab { get; init; }
}
