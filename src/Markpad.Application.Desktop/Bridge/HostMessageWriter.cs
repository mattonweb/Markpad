namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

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
            writer.WriteString("tabId", tab.ToString());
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
            writer.WriteString("tabId", tab.ToString());
            writer.WriteNumber("position", position.Value);
        });
    }

    /// <summary>
    /// Writes the script that hands the page a tab's whole text, for a tab it does not hold yet or one whose text the
    /// host replaced.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <returns>The script.</returns>
    public static string Load(TabSnapshot tab, PageMode mode)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return Script(writer =>
        {
            writer.WriteString("type", "load");
            writer.WriteString("tabId", tab.Id.ToString());
            writer.WriteNumber("version", tab.Version.Value);
            writer.WriteString("mode", ModeName(mode));
            writer.WriteString("text", (tab.Text ?? SessionText.Empty).Value);
            writer.WriteNumber("cursor", tab.Cursor.Value);
            writer.WriteNumber("scrollTop", tab.ScrollTop.Value);
        });
    }

    /// <summary>
    /// Writes the script that shows a tab the page holds, in a mode.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <returns>The script.</returns>
    public static string Select(TabId tab, PageMode mode)
    {
        return Script(writer =>
        {
            writer.WriteString("type", "select");
            writer.WriteString("tabId", tab.ToString());
            writer.WriteString("mode", ModeName(mode));
        });
    }

    /// <summary>
    /// Writes the script that makes the page forget a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string Close(TabId tab)
    {
        return TabScript("close", tab);
    }

    /// <summary>
    /// Writes the script that asks the page to send a tab's edits now and answer <c>flushed</c>.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    public static string Flush(TabId tab)
    {
        return TabScript("flush", tab);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a mode's name in the bridge.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <returns>The name.</returns>
    private static string ModeName(PageMode mode)
    {
        return mode switch
        {
            PageMode.Read => "read",
            PageMode.PlainText => "plainText",
            _ => "source",
        };
    }

    /// <summary>
    /// Writes a script whose message has only a type and a tab.
    /// </summary>
    /// <param name="type">The message's type.</param>
    /// <param name="tab">The tab.</param>
    /// <returns>The script.</returns>
    private static string TabScript(string type, TabId tab)
    {
        return Script(writer =>
        {
            writer.WriteString("type", type);
            writer.WriteString("tabId", tab.ToString());
        });
    }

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
