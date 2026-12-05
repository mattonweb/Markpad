namespace Markpad.Adapter.Documents.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Keeps the window's tabs and their unsaved text across quits, crashes and restarts, in the session folder that
/// <see cref="Configuration.DocumentsOptions.SessionFolder"/> names (PRD SESS-1 to SESS-9, docs/SDD.md section 5.6).
/// Every write is atomic, so a crash mid-write leaves the previous version. The store's text is never logged.
/// </summary>
public interface ISessionStore
{
    /// <summary>
    /// Reads the tab list.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The tabs, or <see cref="SessionState.Empty"/> when there is no store or it cannot be read.</returns>
    Task<SessionState> ReadSessionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the tab list.
    /// </summary>
    /// <param name="session">The tabs.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns><see langword="true"/> when the list is on disk; <see langword="false"/> when it could not be written
    /// and the previous list remains.</returns>
    Task<bool> WriteSessionAsync(SessionState session, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a tab's unsaved text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The text, or <see langword="null"/> when the tab has none or it cannot be read.</returns>
    Task<UnsavedText?> ReadTextAsync(TabId tab, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a tab's unsaved text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns><see langword="true"/> when the text is on disk; <see langword="false"/> when it could not be written
    /// and the previous text remains.</returns>
    Task<bool> WriteTextAsync(TabId tab, UnsavedText text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a tab's unsaved text, after the tab is saved or closed. Deleting text a tab does not have does nothing.
    /// </summary>
    /// <param name="tab">The tab.</param>
    void DeleteText(TabId tab);

    /// <summary>
    /// Deletes the unsaved text of every tab the session does not list, which a crash between writes can leave.
    /// </summary>
    /// <param name="session">The session as restored.</param>
    void RemoveOrphans(SessionState session);
}
