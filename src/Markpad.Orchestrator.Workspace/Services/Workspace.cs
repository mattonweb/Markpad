namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Configuration;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Entities;

/// <summary>
/// The open tabs and their document sessions, across the documents adapter's store, change applier, watcher and
/// session store (docs/SDD.md sections 5.3 to 5.6).
/// </summary>
internal sealed class Workspace : IWorkspace
{
    #region Private Fields

    /// <summary>
    /// Reads and saves files.
    /// </summary>
    private readonly IDocumentStore _documents;

    /// <summary>
    /// Applies the page's change sets.
    /// </summary>
    private readonly IChangeApplier _applier;

    /// <summary>
    /// Keeps tabs across restarts.
    /// </summary>
    private readonly ISessionStore _sessionStore;

    /// <summary>
    /// Holds every tab's session.
    /// </summary>
    private readonly SessionBook _book;

    /// <summary>
    /// Watches each tab's file.
    /// </summary>
    private readonly DiskWatches _watches;

    /// <summary>
    /// Writes the session store.
    /// </summary>
    private readonly SessionWriter _writer;

    /// <summary>
    /// The recent-files list, which records each file opened or saved.
    /// </summary>
    private readonly RecentFiles _recent;

    /// <summary>
    /// The workspace's options.
    /// </summary>
    private readonly WorkspaceOptions _options;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="Workspace"/> class.
    /// </summary>
    /// <param name="documents">Reads and saves files.</param>
    /// <param name="applier">Applies the page's change sets.</param>
    /// <param name="sessionStore">Keeps tabs across restarts.</param>
    /// <param name="book">Holds every tab's session.</param>
    /// <param name="watches">Watches each tab's file.</param>
    /// <param name="writer">Writes the session store.</param>
    /// <param name="recent">The recent-files list, which records each file opened or saved.</param>
    /// <param name="options">The workspace's options.</param>
    public Workspace(
        IDocumentStore documents,
        IChangeApplier applier,
        ISessionStore sessionStore,
        SessionBook book,
        DiskWatches watches,
        SessionWriter writer,
        RecentFiles recent,
        WorkspaceOptions options)
    {
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(applier);
        ArgumentNullException.ThrowIfNull(sessionStore);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(watches);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(recent);
        ArgumentNullException.ThrowIfNull(options);
        this._documents = documents;
        this._applier = applier;
        this._sessionStore = sessionStore;
        this._book = book;
        this._watches = watches;
        this._writer = writer;
        this._recent = recent;
        this._options = options;
    }

    #endregion

    #region Events

    /// <inheritdoc/>
    public event EventHandler<TabNoticeEventArgs>? Noticed;

    #endregion

    #region Properties

    /// <inheritdoc/>
    public ImmutableArray<TabSnapshot> Tabs => this._book.All().Select(SessionMapper.ToSnapshot).ToImmutableArray();

    /// <inheritdoc/>
    public bool KeepsSession => this._options.RestoreSession;

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<OpenOutcome> OpenAsync(
        DocumentPath path,
        TabMode mode,
        LineEnding firstEnding = LineEnding.CarriageReturnLineFeed,
        CancellationToken cancellationToken = default)
    {
        ReadOutcome read = await this._documents.ReadAsync(path, cancellationToken).ConfigureAwait(false);
        if (read.Document is not LoadedDocument document)
        {
            this.ForgetIfGone(path, read.Status);
            return new OpenOutcome { Status = OutcomeMapper.Refusal(read.Status), Size = read.Size };
        }

        this._recent.Add(document.RealPath);
        DocumentSession? existing = this._book.FindByPath(document.RealPath);
        if (existing is not null)
        {
            return new OpenOutcome { Status = OpenStatus.AlreadyOpen, Tab = SessionMapper.ToSnapshot(existing) };
        }

        DocumentSession untitled = SessionChanges.Untitled(NewTabId(), mode, this._book.NextOrder());
        DocumentSession session = SessionChanges.Opened(untitled, document, firstEnding);
        this._book.Add(session);
        this.Watch(session);
        this._writer.ListChanged();
        return new OpenOutcome { Status = OpenStatus.Opened, Tab = SessionMapper.ToSnapshot(session) };
    }

    /// <inheritdoc/>
    public TabSnapshot CreateUntitled(TabMode mode, FormatChoice? format = null)
    {
        DocumentSession untitled = SessionChanges.Untitled(NewTabId(), mode, this._book.NextOrder());
        DocumentSession session = format is null ? untitled : SessionChanges.Formatted(untitled, format);
        this._book.Add(session);
        this._writer.TextChanged(session.Id);
        return SessionMapper.ToSnapshot(session);
    }

    /// <inheritdoc/>
    public EditOutcome Edit(TabId tab, TextVersion version, ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        (DocumentSession? before, DocumentSession? after) = this._book.Update(
            tab,
            session => this.ApplyEdit(session, version, changes));
        if (before?.Text is null || after is null)
        {
            return new EditOutcome { Status = EditStatus.UnknownTab };
        }

        if (ReferenceEquals(before, after))
        {
            return new EditOutcome { Status = EditStatus.Resync, Tab = SessionMapper.ToSnapshot(after) };
        }

        this._writer.TextChanged(tab);
        return new EditOutcome { Status = EditStatus.Applied, Tab = SessionMapper.ToSnapshot(after) };
    }

    /// <inheritdoc/>
    public Task<TabSaveOutcome> SaveAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        DocumentSession? session = this._book.Find(tab);
        if (session?.Text is null)
        {
            return Task.FromResult(new TabSaveOutcome { Status = TabSaveStatus.UnknownTab });
        }

        bool needsPath = session.Path is null || session.Disk == DiskState.Missing || session.ReadOnly;
        return needsPath
            ? Task.FromResult(new TabSaveOutcome
            {
                Status = TabSaveStatus.NeedsPath,
                Tab = SessionMapper.ToSnapshot(session),
            })
            : this.SaveToAsync(session, session.Path!.Value, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<TabSaveOutcome> SaveAsAsync(TabId tab, DocumentPath path, CancellationToken cancellationToken = default)
    {
        DocumentSession? session = this._book.Find(tab);
        return session?.Text is null
            ? Task.FromResult(new TabSaveOutcome { Status = TabSaveStatus.UnknownTab })
            : this.SaveToAsync(session, path, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<TabSnapshot?> ReloadAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        DocumentSession? session = this._book.Find(tab);
        if (session?.Path is not DocumentPath path)
        {
            return session is null ? null : SessionMapper.ToSnapshot(session);
        }

        ReadOutcome read = await this._documents
            .ReadAsync(path, session.ReadAs, cancellationToken)
            .ConfigureAwait(false);
        (_, DocumentSession? after) = this._book.Update(tab, current => SessionChanges.Reloaded(current, read));
        this._writer.TextChanged(tab);
        return after is null ? null : SessionMapper.ToSnapshot(after);
    }

    /// <inheritdoc/>
    public async Task<OpenOutcome> ReopenAsync(
        TabId tab,
        CodePage encoding,
        CancellationToken cancellationToken = default)
    {
        if (this._book.Find(tab)?.Path is not DocumentPath path)
        {
            return new OpenOutcome { Status = OpenStatus.NotFound };
        }

        ReadOutcome read = await this._documents.ReadAsync(path, encoding, cancellationToken).ConfigureAwait(false);
        if (read.Document is not LoadedDocument document)
        {
            return new OpenOutcome { Status = OutcomeMapper.Refusal(read.Status), Size = read.Size };
        }

        (_, DocumentSession? after) = this._book.Update(tab, current => SessionChanges.Reopened(current, document));
        this._writer.TextChanged(tab);
        return new OpenOutcome
        {
            Status = OpenStatus.Opened,
            Tab = after is null ? null : SessionMapper.ToSnapshot(after),
        };
    }

    /// <inheritdoc/>
    public TabSnapshot? KeepMine(TabId tab)
    {
        (_, DocumentSession? after) = this._book.Update(tab, SessionChanges.KeepMine);
        return after is null ? null : SessionMapper.ToSnapshot(after);
    }

    /// <inheritdoc/>
    public TabSnapshot? ChangeFormat(TabId tab, FormatChoice choice)
    {
        (_, DocumentSession? after) = this._book.Update(tab, session => SessionChanges.Reformatted(session, choice));
        this._writer.TextChanged(tab);
        return after?.Text is null ? null : SessionMapper.ToSnapshot(after);
    }

    /// <inheritdoc/>
    public void UpdateView(TabId tab, TabMode mode, TextPosition cursor, TextPosition scrollTop)
    {
        this._book.Update(tab, session => SessionChanges.Viewed(session, mode, cursor, scrollTop));
        this._writer.ListChanged();
    }

    /// <inheritdoc/>
    public void Arrange(ImmutableArray<TabId> order, TabId? selected)
    {
        for (int index = 0; index < order.Length; index++)
        {
            int place = index;
            this._book.Update(order[index], session => SessionChanges.Arranged(session, place, selected));
        }

        this._writer.ListChanged();
    }

    /// <inheritdoc/>
    public void Close(TabId tab)
    {
        this._watches.Stop(tab);
        this._book.Remove(tab);
        this._writer.Forget(tab);
    }

    /// <inheritdoc/>
    public async Task<TabId?> RestoreAsync(CancellationToken cancellationToken = default)
    {
        if (!this._options.RestoreSession)
        {
            return null;
        }

        SessionState state = await this._sessionStore.ReadSessionAsync(cancellationToken).ConfigureAwait(false);
        this._sessionStore.RemoveOrphans(state);
        for (int index = 0; index < state.Tabs.Length; index++)
        {
            TabState tab = state.Tabs[index];
            this._book.Add(SessionChanges.Restored(tab, index, tab.Id == state.Selected));
        }

        TabId? selected = state.Selected ?? state.Tabs.Select(static tab => (TabId?)tab.Id).FirstOrDefault();
        if (selected is TabId first)
        {
            await this.LoadAsync(first, cancellationToken).ConfigureAwait(false);
        }

        return selected;
    }

    /// <inheritdoc/>
    public async Task<TabSnapshot?> LoadAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        DocumentSession? session = this._book.Find(tab);
        if (session?.Text is not null || session is null)
        {
            return session is null ? null : SessionMapper.ToSnapshot(session);
        }

        UnsavedText? unsaved = session.HadUnsavedText || session.Path is null
            ? await this._sessionStore.ReadTextAsync(tab, cancellationToken).ConfigureAwait(false)
            : null;
        ReadOutcome? disk = session.Path is DocumentPath path
            ? await this._documents.ReadAsync(path, session.ReadAs, cancellationToken).ConfigureAwait(false)
            : null;
        (_, DocumentSession? after) = this._book.Update(tab, current => SessionChanges.Restore(current, unsaved, disk));
        this.Watch(after);
        return after is null ? null : SessionMapper.ToSnapshot(after);
    }

    /// <inheritdoc/>
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        return Task.WhenAll(this._writer.FlushAsync(cancellationToken), this._recent.FlushAsync());
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Creates a new tab identifier.
    /// </summary>
    /// <returns>The identifier.</returns>
    private static TabId NewTabId()
    {
        return new TabId(Guid.NewGuid());
    }

    /// <summary>
    /// Applies a change set to a session made against its current version.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="version">The version the changes were made against.</param>
    /// <param name="changes">The changes.</param>
    /// <returns>The new session, or the same session when the changes do not apply.</returns>
    private DocumentSession ApplyEdit(DocumentSession session, TextVersion version, ChangeSet changes)
    {
        DocumentText? next = session.Text is null || session.Version != version
            ? null
            : this._applier.Apply(session.Text, changes);
        return next is null ? session : SessionChanges.Edited(session, next);
    }

    /// <summary>
    /// Saves a session's text to a file and records the save.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">A token that cancels the save before the file is replaced.</param>
    /// <returns>The outcome.</returns>
    private async Task<TabSaveOutcome> SaveToAsync(
        DocumentSession session,
        DocumentPath path,
        CancellationToken cancellationToken)
    {
        DocumentText text = session.Text!;
        TextFormat format = session.Format;
        SaveOutcome saved = await this._documents
            .SaveAsync(path, text.Text, format, cancellationToken)
            .ConfigureAwait(false);
        if (saved.Status != SaveStatus.Saved)
        {
            return new TabSaveOutcome
            {
                Status = OutcomeMapper.Failure(saved.Status),
                Tab = SessionMapper.ToSnapshot(session),
            };
        }

        (_, DocumentSession? after) = this._book.Update(
            session.Id,
            current => SessionChanges.Saved(current, text, format, saved));
        if (after is not null && after.Path != session.Path)
        {
            this.Watch(after);
        }

        this._writer.TextChanged(session.Id);
        this._recent.Add(path);
        return new TabSaveOutcome
        {
            Status = TabSaveStatus.Saved,
            Tab = after is null ? null : SessionMapper.ToSnapshot(after),
        };
    }

    /// <summary>
    /// Takes a file off the recent-files list when opening it found it gone.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="status">How the read went.</param>
    private void ForgetIfGone(DocumentPath path, ReadStatus status)
    {
        if (status == ReadStatus.NotFound)
        {
            this._recent.Remove(path);
        }
    }

    /// <summary>
    /// Watches a session's file, when it has one.
    /// </summary>
    /// <param name="session">The session, or <see langword="null"/>.</param>
    private void Watch(DocumentSession? session)
    {
        if (session?.Path is DocumentPath path)
        {
            TabId tab = session.Id;
            this._watches.Start(tab, path, change => this.OnDiskChangeAsync(tab, change));
        }
    }

    /// <summary>
    /// Applies the external-change table to a change the watcher reported, and tells the window.
    /// </summary>
    /// <param name="tab">The tab whose file changed.</param>
    /// <param name="change">The change.</param>
    /// <returns>A task that completes when the change is applied.</returns>
    private async Task OnDiskChangeAsync(TabId tab, DiskChange change)
    {
        DiskChange seen = await this.InChosenEncodingAsync(tab, change).ConfigureAwait(false);
        NoticeKind? notice = null;
        (_, DocumentSession? after) = this._book.Update(tab, session =>
        {
            ExternalDecision decision = SessionChanges.Decide(session, seen);
            notice = decision.Notice;
            return decision.Session;
        });
        if (after is null || notice is not NoticeKind kind)
        {
            return;
        }

        this._writer.TextChanged(tab);
        this.Noticed?.Invoke(this, new TabNoticeEventArgs { Kind = kind, Tab = SessionMapper.ToSnapshot(after) });
    }

    /// <summary>
    /// Reads a changed file again in the encoding the user reopened it in, since the watcher detects one. A file
    /// that is no longer text in it is taken as the watcher read it.
    /// </summary>
    /// <param name="tab">The tab whose file changed.</param>
    /// <param name="change">The change as the watcher read it.</param>
    /// <returns>The change, read in the tab's encoding.</returns>
    private async Task<DiskChange> InChosenEncodingAsync(TabId tab, DiskChange change)
    {
        if (change.Document is null || this._book.Find(tab)?.ReadAs is not CodePage encoding)
        {
            return change;
        }

        ReadOutcome read = await this._documents
            .ReadAsync(change.Path, encoding, CancellationToken.None)
            .ConfigureAwait(false);
        return read.Document is null
            ? change
            : new DiskChange { Kind = change.Kind, Path = change.Path, Document = read.Document };
    }

    #endregion
}
