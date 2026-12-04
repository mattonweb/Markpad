namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;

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
    /// Scrolls to the block holding a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The source offset.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task RevealAsync(TabId tab, SourceOffset position);
}
