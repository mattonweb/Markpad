namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Entities;

/// <summary>
/// Holds every tab's document session. Each change replaces a session with a new value under one lock, so the page's
/// edits, saves and the watcher's reports never see half a change.
/// </summary>
internal sealed class SessionBook
{
    #region Private Fields

    /// <summary>
    /// The lock every read and change takes.
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The sessions, by tab.
    /// </summary>
    private readonly Dictionary<TabId, DocumentSession> _sessions = [];

    #endregion

    #region Public Methods

    /// <summary>
    /// Finds a tab's session.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The session, or <see langword="null"/> when there is no such tab.</returns>
    public DocumentSession? Find(TabId tab)
    {
        lock (this._gate)
        {
            return this._sessions.GetValueOrDefault(tab);
        }
    }

    /// <summary>
    /// Finds the session that shows a file.
    /// </summary>
    /// <param name="path">The file's real path.</param>
    /// <returns>The session, or <see langword="null"/> when no tab shows the file.</returns>
    public DocumentSession? FindByPath(DocumentPath path)
    {
        lock (this._gate)
        {
            return this._sessions.Values.FirstOrDefault(session => session.Path is DocumentPath shown
                && string.Equals(shown.Value, path.Value, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Lists every session in tab-strip order.
    /// </summary>
    /// <returns>The sessions.</returns>
    public ImmutableArray<DocumentSession> All()
    {
        lock (this._gate)
        {
            return this._sessions.Values.OrderBy(static session => session.Order).ToImmutableArray();
        }
    }

    /// <summary>
    /// Gets the place after the last tab.
    /// </summary>
    /// <returns>The place.</returns>
    public int NextOrder()
    {
        lock (this._gate)
        {
            return this._sessions.Count == 0 ? 0 : this._sessions.Values.Max(static session => session.Order) + 1;
        }
    }

    /// <summary>
    /// Adds a session.
    /// </summary>
    /// <param name="session">The session.</param>
    public void Add(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (this._gate)
        {
            this._sessions[session.Id] = session;
        }
    }

    /// <summary>
    /// Replaces a tab's session with the value a change computes from it.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="change">Computes the new session from the current one; returning the same value changes
    /// nothing.</param>
    /// <returns>The session before and after, both <see langword="null"/> when there is no such tab.</returns>
    public (DocumentSession? Before, DocumentSession? After) Update(
        TabId tab,
        Func<DocumentSession, DocumentSession> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (this._gate)
        {
            DocumentSession? before = this._sessions.GetValueOrDefault(tab);
            DocumentSession? after = before is null ? null : change(before);
            this.Store(after);
            return (before, after);
        }
    }

    /// <summary>
    /// Removes a tab's session.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Remove(TabId tab)
    {
        lock (this._gate)
        {
            this._sessions.Remove(tab);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Stores a session, when there is one. The caller holds the lock.
    /// </summary>
    /// <param name="session">The session, or <see langword="null"/>.</param>
    private void Store(DocumentSession? session)
    {
        if (session is not null)
        {
            this._sessions[session.Id] = session;
        }
    }

    #endregion
}
