namespace Markpad.Orchestrator.Workspace.Services;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Entities;

/// <summary>
/// Describes a document session for the window and for the session store.
/// </summary>
internal static class SessionMapper
{
    #region Public Methods

    /// <summary>
    /// Describes the session for the window.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The snapshot.</returns>
    public static TabSnapshot ToSnapshot(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new TabSnapshot
        {
            Id = session.Id,
            Path = session.Path,
            Text = session.Text?.Text,
            Version = session.Version,
            Format = session.Text is null ? null : session.Format,
            Mode = session.Mode,
            Cursor = session.Cursor,
            ScrollTop = session.ScrollTop,
            Modified = session.Modified,
            ReadOnly = session.ReadOnly,
            Disk = session.Disk,
        };
    }

    /// <summary>
    /// Describes the session for the session store.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The tab's entry in <c>session.json</c>.</returns>
    public static TabState ToState(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new TabState
        {
            Id = session.Id,
            Path = session.Path,
            Mode = session.Mode,
            Cursor = session.Cursor,
            ScrollTop = session.ScrollTop,
            Hash = session.Hash,
            Unsaved = session.Text is null ? session.HadUnsavedText : session.Modified,
        };
    }

    #endregion
}
