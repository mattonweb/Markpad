namespace Markpad.Orchestrator.Workspace.Contracts;

using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The open tabs and their document sessions: the authoritative text of each, its version and modified state, saving,
/// decisions about changes made on disk, and keeping the tabs across restarts (docs/SDD.md sections 5.3 to 5.6).
/// Every member is safe to call from any thread.
/// </summary>
public interface IWorkspace
{
    /// <summary>
    /// Raised, on a thread-pool thread, when the workspace changes a tab on its own after another program changed its
    /// file.
    /// </summary>
    event EventHandler<TabNoticeEventArgs>? Noticed;

    /// <summary>
    /// Gets every tab, in tab-strip order.
    /// </summary>
    ImmutableArray<TabSnapshot> Tabs { get; }

    /// <summary>
    /// Gets a value indicating whether the tabs and their unsaved text are kept for the next start, as the
    /// <c>restoreSession</c> setting said when the workspace started (PRD SESS-8). When they are not, quitting must
    /// ask about unsaved changes first.
    /// </summary>
    bool KeepsSession { get; }

    /// <summary>
    /// Opens a file in a new tab, or finds the tab that already shows it, through any link (PRD OPEN-13).
    /// </summary>
    /// <param name="path">The file's path, as the user gave it.</param>
    /// <param name="mode">The mode a new tab starts in.</param>
    /// <param name="firstEnding">The ending the first new line takes in a file with no line breaks to copy
    /// (PRD EDIT-17).</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The outcome.</returns>
    Task<OpenOutcome> OpenAsync(
        DocumentPath path,
        TabMode mode,
        LineEnding firstEnding = LineEnding.CarriageReturnLineFeed,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens an empty untitled tab.
    /// </summary>
    /// <param name="mode">The mode it starts in.</param>
    /// <param name="format">The encoding and line ending its file is saved with (PRD EDIT-17), or
    /// <see langword="null"/> for UTF-8 with CRLF.</param>
    /// <returns>The tab.</returns>
    TabSnapshot CreateUntitled(TabMode mode, FormatChoice? format = null);

    /// <summary>
    /// Applies an editor's change set made against a version of a tab's text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version the changes were made against.</param>
    /// <param name="changes">The changes.</param>
    /// <returns>The outcome.</returns>
    EditOutcome Edit(TabId tab, TextVersion version, ChangeSet changes);

    /// <summary>
    /// Saves a tab to its file.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="cancellationToken">A token that cancels the save before the file is replaced.</param>
    /// <returns>The outcome.</returns>
    Task<TabSaveOutcome> SaveAsync(TabId tab, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a tab to a file the user chose, which the tab then shows.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">A token that cancels the save before the file is replaced.</param>
    /// <returns>The outcome.</returns>
    Task<TabSaveOutcome> SaveAsAsync(TabId tab, DocumentPath path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces a tab's text with its file as it is now: the bar's Reload.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The tab after reloading, or <see langword="null"/> when there is no such tab.</returns>
    Task<TabSnapshot?> ReloadAsync(TabId tab, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces a tab's text with its file read in an encoding the user chose, for a file Markpad read in the wrong
    /// one (PRD EDIT-16). The file is not changed. The tab keeps to the encoding when its file changes on disk and
    /// after a restart. A file that cannot be read in it leaves the tab as it was.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="encoding">The encoding.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The outcome: opened, with the tab, or why the file could not be read.</returns>
    Task<OpenOutcome> ReopenAsync(TabId tab, CodePage encoding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps a tab's text after its file changed on disk: the bar's Keep Mine. The next save overwrites the file.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The tab, or <see langword="null"/> when there is no such tab.</returns>
    TabSnapshot? KeepMine(TabId tab);

    /// <summary>
    /// Changes the encoding and line endings a tab's next save writes, without touching its text (PRD EDIT-10). The
    /// tab is modified until it is saved, unless the choice is what it last loaded or saved.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="choice">The encoding, byte-order mark and line ending.</param>
    /// <returns>The tab, or <see langword="null"/> when there is no such tab or it is not loaded.</returns>
    TabSnapshot? ChangeFormat(TabId tab, FormatChoice choice);

    /// <summary>
    /// Records a tab's mode, cursor and first line in view, for the session store.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="mode">The mode.</param>
    /// <param name="cursor">The cursor's position.</param>
    /// <param name="scrollTop">The position of the first line in view.</param>
    void UpdateView(TabId tab, TabMode mode, TextPosition cursor, TextPosition scrollTop);

    /// <summary>
    /// Records the tab-strip order and the selected tab, for the session store.
    /// </summary>
    /// <param name="order">Every tab, in order.</param>
    /// <param name="selected">The selected tab.</param>
    void Arrange(ImmutableArray<TabId> order, TabId? selected);

    /// <summary>
    /// Closes a tab, discarding its unsaved text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    void Close(TabId tab);

    /// <summary>
    /// Restores the tabs kept at the last quit, with only the selected tab's text read (PRD SESS-1, SESS-6). Each
    /// restored tab is compared with its file as it loads (PRD SESS-5).
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the reads.</param>
    /// <returns>The selected tab, or <see langword="null"/> when nothing was restored. <see cref="Tabs"/> lists them
    /// all.</returns>
    Task<TabId?> RestoreAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a restored tab's text when it is first selected, and compares it with its file.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="cancellationToken">A token that cancels the reads.</param>
    /// <returns>The tab, loaded, or <see langword="null"/> when there is no such tab.</returns>
    Task<TabSnapshot?> LoadAsync(TabId tab, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes every pending change to the session store, the tab list last, before the app quits (PRD SAVE-4).
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the writes.</param>
    /// <returns>A task that completes when the store is up to date.</returns>
    Task FlushAsync(CancellationToken cancellationToken = default);
}
