namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The document page, as the window's view model reaches it: messages in, messages out. The view that hosts the
/// WebView implements it.
/// </summary>
internal interface IDocumentPage
{
    /// <summary>
    /// Raised for each message from the page, after the page reports it is ready.
    /// </summary>
    event EventHandler<PageMessage>? MessageReceived;

    /// <summary>
    /// Shows a tab's rendered HTML. Waits until the page is ready.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version the HTML was rendered from.</param>
    /// <param name="body">The sanitized HTML.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task ShowAsync(TabId tab, DocumentVersion version, HtmlFragment body);

    /// <summary>
    /// Hands the page a Live Preview map, made from a version of a tab's text. Waits until the page is ready.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version the map was made from.</param>
    /// <param name="map">The map.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task ShowMapAsync(TabId tab, TextVersion version, LivePreviewMap map);

    /// <summary>
    /// Scrolls to the block holding a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The source offset.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task RevealAsync(TabId tab, SourceOffset position);

    /// <summary>
    /// Hands the page a tab's whole text, for a tab it does not hold yet or one whose text the host replaced.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task LoadAsync(TabSnapshot tab, PageMode mode);

    /// <summary>
    /// Shows a tab the page holds, in a mode.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task SelectAsync(TabId tab, PageMode mode);

    /// <summary>
    /// Runs a formatting command on the shown tab's editor.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="command">The command.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task RunCommandAsync(TabId tab, FormatCommand command);

    /// <summary>
    /// Inserts text at a tab's cursor, as an edit the page then sends back like any other.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task InsertTextAsync(TabId tab, string text);

    /// <summary>
    /// Makes the page forget a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task CloseAsync(TabId tab);

    /// <summary>
    /// Asks the page to send a tab's edits now; it answers with <see cref="Flushed"/>.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task FlushAsync(TabId tab);
}
