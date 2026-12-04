namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Writes the messages the host sends the page, each as the script that delivers it: a call to
/// <c>window.markpad.receive</c>, which <c>document.js</c> defines. WebView 12.1.2 has no host-to-page message call,
/// so the host runs this script (docs/SDD.md section 4.6). The JSON writer escapes every character that could end the
/// call early, so document text cannot become script.
/// </summary>
internal static class HostMessageWriter
{
    #region Public Methods

    /// <summary>
    /// Writes a tab's rendered HTML, for the page to show.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version this HTML was rendered from.</param>
    /// <param name="body">The sanitized HTML.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Rendered(TabId tab, DocumentVersion version, HtmlFragment body)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "rendered");
            writer.WriteNumber("tabId", tab.Value);
            writer.WriteNumber("version", version.Value);
            writer.WriteString("body", body.Value);
        });
    }

    /// <summary>
    /// Writes a request to scroll a tab to the block holding a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The source offset, such as an outline heading's.</param>
    /// <returns>The script that delivers the message.</returns>
    public static string Reveal(TabId tab, SourceOffset position)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "reveal");
            writer.WriteNumber("tabId", tab.Value);
            writer.WriteNumber("position", position.Value);
        });
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes a message object and wraps it in the call that delivers it.
    /// </summary>
    /// <param name="writeMembers">Writes the object's members.</param>
    /// <returns>The script.</returns>
    private static string Script(Action<Utf8JsonWriter> writeMembers)
    {
        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writeMembers(writer);
            writer.WriteEndObject();
        }

        return "window.markpad.receive(" + Encoding.UTF8.GetString(buffer.WrittenSpan) + ");";
    }

    #endregion Private Methods
}
