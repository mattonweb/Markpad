namespace Markpad.Orchestrator.Workspace.Services;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Turns the document store's refusals into the workspace's own statuses.
/// </summary>
internal static class OutcomeMapper
{
    #region Public Methods

    /// <summary>
    /// Maps a read the store refused to the outcome of opening.
    /// </summary>
    /// <param name="status">The read's status.</param>
    /// <returns>The open status.</returns>
    public static OpenStatus Refusal(ReadStatus status)
    {
        return status switch
        {
            ReadStatus.NotFound =>
                OpenStatus.NotFound,
            ReadStatus.TooLarge =>
                OpenStatus.TooLarge,
            ReadStatus.NotText =>
                OpenStatus.NotText,
            _ =>
                OpenStatus.Unreadable,
        };
    }

    /// <summary>
    /// Maps a save the store did not complete to the outcome of saving a tab.
    /// </summary>
    /// <param name="status">The save's status.</param>
    /// <returns>The tab save status.</returns>
    public static TabSaveStatus Failure(SaveStatus status)
    {
        return status == SaveStatus.Unencodable ? TabSaveStatus.Unencodable : TabSaveStatus.Refused;
    }

    #endregion Public Methods
}
