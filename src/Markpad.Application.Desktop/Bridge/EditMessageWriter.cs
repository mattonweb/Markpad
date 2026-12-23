namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Writes the messages that edit a tab's text from the host: the formatting commands of the toolbar and the menu, a
/// table of a chosen size, and text inserted at the cursor, such as a pasted image's link; and the one that opens the
/// editor's list of problems. Each is a script, as <see cref="HostMessageWriter"/> writes them.
/// </summary>
internal static class EditMessageWriter
{
    #region Public Methods

    /// <summary>
    /// Writes the script that runs a formatting command on the shown tab's editor.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="command">The command.</param>
    /// <returns>The script.</returns>
    public static string Command(TabId tab, FormatCommand command)
    {
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "command");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteString("command", JsonNamingPolicy.CamelCase.ConvertName(command.ToString()));
        });
    }

    /// <summary>
    /// Writes the script that inserts a table of a size at the shown tab's cursor, as the toolbar's size picker does.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="size">The table's size.</param>
    /// <returns>The script.</returns>
    public static string Table(TabId tab, TableSize size)
    {
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "command");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteString("command", "table");
            writer.WriteNumber("columns", size.Columns);
            writer.WriteNumber("rows", size.Rows);
        });
    }

    /// <summary>
    /// Writes the script that inserts text at a tab's cursor, such as the link to a pasted image.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The text.</param>
    /// <returns>The script.</returns>
    public static string InsertText(TabId tab, string text)
    {
        return Insert(tab, text, blocks: false, below: false);
    }

    /// <summary>
    /// Writes the script that inserts Markdown blocks at a tab's cursor on lines of their own, such as a pasted list.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The blocks.</param>
    /// <returns>The script.</returns>
    public static string InsertBlocks(TabId tab, string text)
    {
        return Insert(tab, text, blocks: true, below: false);
    }

    /// <summary>
    /// Writes the script that inserts an image's link at a tab's cursor on a line of its own, and moves the cursor to
    /// the line below, so Live Preview shows the image straight away rather than its Markdown (PRD IMG-11).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="markdown">The image's link.</param>
    /// <returns>The script.</returns>
    public static string InsertImage(TabId tab, string markdown)
    {
        return Insert(tab, markdown, blocks: true, below: true);
    }

    /// <summary>
    /// Writes the script that opens or closes the list of the shown tab's syntax problems (PRD PLAIN-8).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string ProblemList(TabId tab)
    {
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "problemList");
            writer.WriteString("tabId", tab.ToString());
        });
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes the script that inserts text at a tab's cursor.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The text.</param>
    /// <param name="blocks">Whether the text is Markdown blocks, which go on lines of their own.</param>
    /// <param name="below">Whether the cursor goes to the line below the blocks, so an image shows at once.</param>
    /// <returns>The script.</returns>
    private static string Insert(TabId tab, string text, bool blocks, bool below)
    {
        ArgumentNullException.ThrowIfNull(text);
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "insertText");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteString("text", text);
            writer.WriteBoolean("blocks", blocks);
            writer.WriteBoolean("below", below);
        });
    }

    #endregion Private Methods
}
