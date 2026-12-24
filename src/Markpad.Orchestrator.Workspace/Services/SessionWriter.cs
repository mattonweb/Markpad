namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Configuration;
using Markpad.Orchestrator.Workspace.Entities;

/// <summary>
/// Writes the session store behind the user's back: a tab's unsaved text at most a second after it changes, and the
/// tab list after every change to it, one write at a time (docs/SDD.md section 5.6). Typing never waits for a write.
/// </summary>
internal sealed class SessionWriter : IDisposable
{
    /// <summary>
    /// How long after a change its write starts. Changes during the wait join the same write, so continuous typing
    /// is written every second and the last change is on disk within two (PRD SESS-2).
    /// </summary>
    public static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The pending write of the tab list, kept beside the tabs' pending writes under an identifier no tab has.
    /// </summary>
    private static readonly TabId ListSlot = new TabId(Guid.AllBitsSet);

    #region Private Fields

    /// <summary>
    /// The timer of each pending write.
    /// </summary>
    private readonly ConcurrentDictionary<TabId, ITimer> _pending = new ConcurrentDictionary<TabId, ITimer>();

    /// <summary>
    /// Lets one write run at a time, so two writes never share a temporary file.
    /// </summary>
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

    /// <summary>
    /// The session store.
    /// </summary>
    private readonly ISessionStore _store;

    /// <summary>
    /// The sessions whose state is written.
    /// </summary>
    private readonly SessionBook _book;

    /// <summary>
    /// The clock the delays run on.
    /// </summary>
    private readonly TimeProvider _clock;

    /// <summary>
    /// The workspace's options, which say whether the store is written at all.
    /// </summary>
    private readonly WorkspaceOptions _options;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionWriter"/> class.
    /// </summary>
    /// <param name="store">The session store.</param>
    /// <param name="book">The sessions whose state is written.</param>
    /// <param name="clock">The clock the delays run on.</param>
    /// <param name="options">The workspace's options.</param>
    public SessionWriter(ISessionStore store, SessionBook book, TimeProvider clock, WorkspaceOptions options)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(options);
        this._store = store;
        this._book = book;
        this._clock = clock;
        this._options = options;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Schedules writing a tab's text, and the tab list after it.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void TextChanged(TabId tab)
    {
        this.Schedule(tab);
    }

    /// <summary>
    /// Schedules writing the tab list.
    /// </summary>
    public void ListChanged()
    {
        this.Schedule(ListSlot);
    }

    /// <summary>
    /// Forgets a closed tab: its pending write is dropped, its text deleted, and the tab list rewritten.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Forget(TabId tab)
    {
        if (!this._options.RestoreSession)
        {
            return;
        }

        this.Cancel(tab);
        this._store.DeleteText(tab);
        this.ListChanged();
    }

    /// <summary>
    /// Runs every pending write now, the tab list last (PRD SAVE-4).
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the writes.</param>
    /// <returns>A task that completes when the store is up to date.</returns>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        if (!this._options.RestoreSession)
        {
            return;
        }

        foreach (TabId tab in this._pending.Keys.Where(static slot => slot != ListSlot).ToArray())
        {
            this.Cancel(tab);
            await this.WriteTextAsync(tab, cancellationToken).ConfigureAwait(false);
        }

        this.Cancel(ListSlot);
        await this.WriteListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (TabId slot in this._pending.Keys)
        {
            this.Cancel(slot);
        }

        this._gate.Dispose();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Starts a write's delay, unless one is already waiting for the same slot.
    /// </summary>
    /// <param name="slot">The tab, or the tab list's slot.</param>
    private void Schedule(TabId slot)
    {
        if (!this._options.RestoreSession || this._pending.ContainsKey(slot))
        {
            return;
        }

        ITimer timer = this._clock.CreateTimer(_ => this.Fire(slot), null, Delay, Timeout.InfiniteTimeSpan);
        if (!this._pending.TryAdd(slot, timer))
        {
            timer.Dispose();
        }
    }

    /// <summary>
    /// Drops a pending write.
    /// </summary>
    /// <param name="slot">The tab, or the tab list's slot.</param>
    private void Cancel(TabId slot)
    {
        if (this._pending.TryRemove(slot, out ITimer? timer))
        {
            timer.Dispose();
        }
    }

    /// <summary>
    /// Starts a write whose delay has passed, from the timer's callback.
    /// </summary>
    /// <param name="slot">The tab, or the tab list's slot.</param>
    private void Fire(TabId slot)
    {
        if (!this._pending.TryRemove(slot, out ITimer? timer))
        {
            return;
        }

        timer.Dispose();
        _ = slot == ListSlot
            ? this.WriteListAsync(CancellationToken.None)
            : this.WriteTextAsync(slot, CancellationToken.None);
    }

    /// <summary>
    /// Writes a tab's unsaved text, or deletes it when the tab has none, then the tab list.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>A task that completes when both are written.</returns>
    private async Task WriteTextAsync(TabId tab, CancellationToken cancellationToken)
    {
        DocumentSession? session = this._book.Find(tab);
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await this.StoreTextAsync(session, cancellationToken).ConfigureAwait(false);
            await this._store.WriteSessionAsync(this.ListState(), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <summary>
    /// Writes the tab list.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>A task that completes when the list is written.</returns>
    private async Task WriteListAsync(CancellationToken cancellationToken)
    {
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await this._store.WriteSessionAsync(this.ListState(), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <summary>
    /// Writes a loaded session's text when it is modified, and deletes it when it is not. An untitled tab is written
    /// even when it is empty, since no file keeps the format it is to be saved in. The caller holds the gate.
    /// </summary>
    /// <param name="session">The session, or <see langword="null"/> when the tab has closed.</param>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>A task that completes when the text is written or deleted.</returns>
    private async Task StoreTextAsync(DocumentSession? session, CancellationToken cancellationToken)
    {
        if (session?.Text is null)
        {
            return;
        }

        if (!session.Modified && session.Path is not null)
        {
            this._store.DeleteText(session.Id);
            return;
        }

        UnsavedText text = new UnsavedText { Text = session.Text.Text, Format = session.Format };
        await this._store.WriteTextAsync(session.Id, text, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Describes every tab for <c>session.json</c>.
    /// </summary>
    /// <returns>The tab list.</returns>
    private SessionState ListState()
    {
        DocumentSession[] sessions = this._book.All().ToArray();
        return new SessionState
        {
            Tabs = sessions.Select(SessionMapper.ToState).ToImmutableArray(),
            Selected = sessions
                .Where(static session => session.Selected)
                .Select(static session => (TabId?)session.Id)
                .FirstOrDefault(),
        };
    }

    #endregion
}
