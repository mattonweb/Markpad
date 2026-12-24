namespace Markpad.Application.Desktop.Services;

using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// One window's view of the workspace, which every window shares (PRD TAB-4). Everything passes through, but for the
/// tab order: a window knows only its own tabs, so its order goes to the window set, which gives the workspace every
/// window's tabs in a row.
/// </summary>
internal sealed class WindowWorkspace : IWorkspace
{
    /// <summary>
    /// The workspace every window shares.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// Gives the workspace every window's tabs in order, and the selected tab of the window used last.
    /// </summary>
    private readonly Action _arrange;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowWorkspace"/> class.
    /// </summary>
    /// <param name="workspace">The workspace every window shares.</param>
    /// <param name="arrange">Gives the workspace every window's tabs in order.</param>
    public WindowWorkspace(IWorkspace workspace, Action arrange)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(arrange);
        this._workspace = workspace;
        this._arrange = arrange;
    }

    #endregion Constructors

    #region Events

    /// <inheritdoc/>
    public event EventHandler<TabNoticeEventArgs>? Noticed
    {
        add => this._workspace.Noticed += value;
        remove => this._workspace.Noticed -= value;
    }

    #endregion Events

    #region Properties

    /// <inheritdoc/>
    public ImmutableArray<TabSnapshot> Tabs => this._workspace.Tabs;

    /// <inheritdoc/>
    public bool KeepsSession => this._workspace.KeepsSession;

    #endregion Properties

    #region Public Methods

    /// <inheritdoc/>
    public Task<OpenOutcome> OpenAsync(
        DocumentPath path,
        TabMode mode,
        LineEnding firstEnding = LineEnding.CarriageReturnLineFeed,
        CancellationToken cancellationToken = default)
    {
        return this._workspace.OpenAsync(path, mode, firstEnding, cancellationToken);
    }

    /// <inheritdoc/>
    public TabSnapshot CreateUntitled(TabMode mode, FormatChoice? format = null)
    {
        return this._workspace.CreateUntitled(mode, format);
    }

    /// <inheritdoc/>
    public EditOutcome Edit(TabId tab, TextVersion version, ChangeSet changes)
    {
        return this._workspace.Edit(tab, version, changes);
    }

    /// <inheritdoc/>
    public Task<TabSaveOutcome> SaveAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        return this._workspace.SaveAsync(tab, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<TabSaveOutcome> SaveAsAsync(
        TabId tab,
        DocumentPath path,
        CancellationToken cancellationToken = default)
    {
        return this._workspace.SaveAsAsync(tab, path, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<TabSnapshot?> ReloadAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        return this._workspace.ReloadAsync(tab, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<OpenOutcome> ReopenAsync(
        TabId tab,
        CodePage encoding,
        CancellationToken cancellationToken = default)
    {
        return this._workspace.ReopenAsync(tab, encoding, cancellationToken);
    }

    /// <inheritdoc/>
    public TabSnapshot? KeepMine(TabId tab)
    {
        return this._workspace.KeepMine(tab);
    }

    /// <inheritdoc/>
    public TabSnapshot? ChangeFormat(TabId tab, FormatChoice choice)
    {
        return this._workspace.ChangeFormat(tab, choice);
    }

    /// <inheritdoc/>
    public void UpdateView(TabId tab, TabMode mode, TextPosition cursor, TextPosition scrollTop)
    {
        this._workspace.UpdateView(tab, mode, cursor, scrollTop);
    }

    /// <summary>
    /// Gives the workspace every window's tabs in order, rather than this window's alone.
    /// </summary>
    /// <param name="order">This window's tabs, which the window set reads from the window itself.</param>
    /// <param name="selected">This window's selected tab, which the window set reads from the window itself.</param>
    public void Arrange(ImmutableArray<TabId> order, TabId? selected)
    {
        this._arrange();
    }

    /// <inheritdoc/>
    public void Close(TabId tab)
    {
        this._workspace.Close(tab);
    }

    /// <inheritdoc/>
    public Task<TabId?> RestoreAsync(CancellationToken cancellationToken = default)
    {
        return this._workspace.RestoreAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public Task<TabSnapshot?> LoadAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        return this._workspace.LoadAsync(tab, cancellationToken);
    }

    /// <inheritdoc/>
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        return this._workspace.FlushAsync(cancellationToken);
    }

    #endregion Public Methods
}
