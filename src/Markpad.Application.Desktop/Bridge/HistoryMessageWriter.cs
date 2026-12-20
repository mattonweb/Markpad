namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Writes what carries a tab's undo history to another window's page (PRD TAB-4): the flush that asks the page for it
/// with the tab's last edits, and the part of the other page's load message that gives it back. Each is written as
/// <see cref="HostMessageWriter"/> writes its messages.
/// </summary>
internal static class HistoryMessageWriter
{
    #region Public Methods

    /// <summary>
    /// Writes the script that asks the page to send a tab's edits now and answer <c>flushed</c> with its undo history,
    /// before the tab moves to another window.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string Flush(TabId tab)
    {
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "flush");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteBoolean("history", true);
        });
    }

    /// <summary>
    /// Writes a moved tab's undo history into its load message, when the history belongs to the text the message
    /// gives; a history for another version would undo the wrong edits, so it is left out.
    /// </summary>
    /// <param name="writer">Writes the load message.</param>
    /// <param name="version">The version of the text the message gives.</param>
    /// <param name="history">The history, or <see langword="null"/> for a tab that did not move.</param>
    public static void WriteHistory(Utf8JsonWriter writer, TextVersion version, EditHistory? history)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (history is null || history.Version != version)
        {
            return;
        }

        writer.WritePropertyName("history");
        writer.WriteRawValue(history.Json);
    }

    #endregion Public Methods
}
