namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Spelling.Contracts;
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
    /// Hands the page a YAML or TOML tab's syntax problems, found in a version of its text, for the editor to underline
    /// (PRD PLAIN-7). None clears the underlines. Waits until the page is ready.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="version">The version the problems were found in.</param>
    /// <param name="problems">The problems.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task ShowProblemsAsync(TabId tab, TextVersion version, ImmutableArray<SyntaxProblem> problems);

    /// <summary>
    /// Opens the list of the shown tab's syntax problems and gives it the keyboard, or closes it when it is open
    /// (PRD PLAIN-8).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task ToggleProblemListAsync(TabId tab);

    /// <summary>
    /// Hands the page a tab's headings, which the editor offers while a link to one is typed. Waits until the page is
    /// ready.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="headings">The whole document's headings.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task ShowHeadingsAsync(TabId tab, OutlineHeading[] headings);

    /// <summary>
    /// Scrolls to the block holding a source offset.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="position">The source offset.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task RevealAsync(TabId tab, SourceOffset position);

    /// <summary>
    /// Answers the page's request for a link's preview.
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="preview">The preview, or <see langword="null"/> when the link has none.</param>
    /// <returns>A task that completes when the page has it.</returns>
    Task ShowLinkPreviewAsync(PreviewRequest request, LinkPreview? preview);

    /// <summary>
    /// Answers the page's request for a word's spelling advice.
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="advice">The advice.</param>
    /// <returns>A task that completes when the page has it.</returns>
    Task ShowSpellingAsync(SpellingRequest request, SpellingAdvice advice);

    /// <summary>
    /// Answers the page's request to check the words in view.
    /// </summary>
    /// <param name="request">The request answered.</param>
    /// <param name="misspelled">The words that are misspelled.</param>
    /// <returns>A task that completes when the page has it.</returns>
    Task ShowMisspelledAsync(SpellingRequest request, ImmutableArray<SpelledWord> misspelled);

    /// <summary>
    /// Hands the page a tab's whole text, for a tab it does not hold yet or one whose text the host replaced, with
    /// the undo history of a tab moved from another window.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <param name="mode">How the page shows it.</param>
    /// <param name="history">The moved tab's undo history, or <see langword="null"/>.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task LoadAsync(TabSnapshot tab, PageMode mode, EditHistory? history);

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
    /// Inserts a table of a size at the shown tab's cursor.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="size">The table's size.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task InsertTableAsync(TabId tab, TableSize size);

    /// <summary>
    /// Inserts text at a tab's cursor, as an edit the page then sends back like any other.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task InsertTextAsync(TabId tab, string text);

    /// <summary>
    /// Inserts Markdown blocks at a tab's cursor on lines of their own, with a blank line between them and any text
    /// before or after, as an edit the page then sends back like any other.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="text">The blocks.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task InsertBlocksAsync(TabId tab, string text);

    /// <summary>
    /// Inserts an image's link at a tab's cursor on a line of its own, with the cursor moved to the line below so the
    /// image shows straight away, as an edit the page then sends back like any other.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="markdown">The image's link.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task InsertImageAsync(TabId tab, string markdown);

    /// <summary>
    /// Makes the page forget a closed tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task CloseAsync(TabId tab);

    /// <summary>
    /// Asks the page to send a tab's edits now; it answers with <see cref="Flushed"/>, which carries the tab's undo
    /// history when asked for it, before the tab moves to another window.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="withHistory">Whether the answer carries the tab's undo history.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task FlushAsync(TabId tab, bool withHistory);

    /// <summary>
    /// Lays out a document in the page's print copy, which printing and PDF show (PRD EXP-4), and waits until its
    /// images are loaded and its drawings drawn.
    /// </summary>
    /// <param name="title">The document's title, which the PDF and the print dialog take.</param>
    /// <param name="body">The document's sanitized HTML, as Read mode renders it.</param>
    /// <returns>
    /// <see langword="true"/> when the copy is ready; <see langword="false"/> when the page did not answer.
    /// </returns>
    Task<bool> PrepareToPrintAsync(string title, HtmlFragment body);

    /// <summary>
    /// Lays out a plain-text document in the page's print copy, in the editor's font with long lines wrapped
    /// (PRD PLAIN-5).
    /// </summary>
    /// <param name="title">The document's title, which the PDF and the print dialog take.</param>
    /// <param name="text">The document's text.</param>
    /// <returns>
    /// <see langword="true"/> when the copy is ready; <see langword="false"/> when the page did not answer.
    /// </returns>
    Task<bool> PrepareToPrintTextAsync(string title, string text);

    /// <summary>
    /// Has the page copy a document as rich text (PRD EXP-5). The page answers with a <see cref="Bridge.RichTextCopied"/>
    /// message once the copy is made.
    /// </summary>
    /// <param name="body">The document's sanitized HTML, as Read mode renders it.</param>
    /// <returns>A task that completes when the page has the message.</returns>
    Task CopyRichTextAsync(HtmlFragment body);

    /// <summary>
    /// Shows the print dialog for the print copy. It returns at once; the dialog prints or closes by itself.
    /// </summary>
    /// <returns>Whether the page can print here.</returns>
    bool ShowPrintDialog();

    /// <summary>
    /// Writes the print copy as a PDF file.
    /// </summary>
    /// <param name="target">The PDF file.</param>
    /// <param name="page">The paper and margins.</param>
    /// <returns>Whether the file was written.</returns>
    Task<bool> PrintToPdfAsync(DocumentPath target, PdfPageSetup page);
}
