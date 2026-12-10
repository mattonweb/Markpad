namespace Markpad.Application.Desktop.Bridge;

using System;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Writes the messages that have the page lay a document out to leave Markpad: on paper or as PDF (PRD EXP-4,
/// PLAIN-5), or as rich text on the clipboard (PRD EXP-5). Each is a script, as <see cref="HostMessageWriter"/>
/// writes them.
/// </summary>
internal static class PrintMessageWriter
{
    #region Public Methods

    /// <summary>
    /// Writes the script that lays out a document in the page's print copy, before the host prints it or writes it as
    /// PDF (PRD EXP-4). The page answers <c>printReady</c>.
    /// </summary>
    /// <param name="title">The document's title, which the page takes as its own.</param>
    /// <param name="body">The document's sanitized HTML, as Read mode renders it.</param>
    /// <returns>The script.</returns>
    public static string Print(string title, HtmlFragment body)
    {
        ArgumentNullException.ThrowIfNull(title);
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "print");
            writer.WriteString("title", title);
            writer.WriteString("body", body.Value);
        });
    }

    /// <summary>
    /// Writes a plain-text document, for the page to lay out in its print copy in the editor's font (PRD PLAIN-5).
    /// </summary>
    /// <param name="title">The document's title, which the PDF and the print dialog take.</param>
    /// <param name="text">The document's text, which the page shows as text, never as HTML.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string PrintText(string title, string text)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "printText");
            writer.WriteString("title", title);
            writer.WriteString("text", text);
        });
    }

    /// <summary>
    /// Writes a document, for the page to copy as rich text (PRD EXP-5). The page answers <c>richText</c>.
    /// </summary>
    /// <param name="body">The document's sanitized HTML, as Read mode renders it.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string CopyRichText(HtmlFragment body)
    {
        return HostMessageWriter.Script(writer =>
        {
            writer.WriteString("type", "copyRichText");
            writer.WriteString("body", body.Value);
        });
    }

    #endregion Public Methods
}
