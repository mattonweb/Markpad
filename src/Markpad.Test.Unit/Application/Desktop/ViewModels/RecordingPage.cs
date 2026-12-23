namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// A document page that records the formatting commands and the text it is sent, and does nothing else.
/// </summary>
internal sealed class RecordingPage : IDocumentPage
{
    /// <inheritdoc/>
    public event EventHandler<PageMessage>? MessageReceived
    {
        add
        {
            // This page sends no messages.
        }

        remove
        {
            // This page sends no messages.
        }
    }

    /// <summary>
    /// Gets the commands sent, with their tabs, in order.
    /// </summary>
    public List<(TabId Tab, FormatCommand Command)> Commands { get; } = [];

    /// <summary>
    /// Gets the tables inserted, with their tabs, in order.
    /// </summary>
    public List<(TabId Tab, TableSize Size)> Tables { get; } = [];

    /// <summary>
    /// Gets the text inserted, with its tabs and whether it was inserted as blocks, in order.
    /// </summary>
    public List<(TabId Tab, string Text, bool Blocks)> Inserted { get; } = [];

    /// <summary>
    /// Gets the image links inserted on lines of their own, with their tabs, in order.
    /// </summary>
    public List<(TabId Tab, string Markdown)> Images { get; } = [];

    /// <summary>
    /// Gets the answers to requests for link previews, in order.
    /// </summary>
    public List<(PreviewRequest Request, LinkPreview? Preview)> Previews { get; } = [];

    /// <summary>
    /// Gets the answers to requests for spelling advice, in order.
    /// </summary>
    public List<(SpellingRequest Request, SpellingAdvice Advice)> Spellings { get; } = [];

    /// <summary>
    /// Gets the answers to requests to check the words in view, in order.
    /// </summary>
    public List<(SpellingRequest Request, ImmutableArray<SpelledWord> Misspelled)> Misspellings { get; } = [];

    /// <summary>
    /// Gets the syntax problems sent, with their tabs and versions, in order.
    /// </summary>
    public List<(TabId Tab, TextVersion Version, ImmutableArray<SyntaxProblem> Problems)> Problems { get; } = [];

    /// <summary>
    /// Gets the tabs whose list of problems was opened or closed, in order.
    /// </summary>
    public List<TabId> ProblemLists { get; } = [];

    /// <summary>
    /// Gets the tabs selected, in order.
    /// </summary>
    public List<TabId> Selected { get; } = [];

    /// <summary>
    /// Gets the tabs whose text the page was handed, with the undo history each brought, in order.
    /// </summary>
    public List<(TabId Tab, EditHistory? History)> Loads { get; } = [];

    /// <summary>
    /// Gets or sets what each load waits for, as the real page's messages wait until the page is ready.
    /// </summary>
    public Task Loading { get; set; } = Task.CompletedTask;

    /// <inheritdoc/>
    public Task RunCommandAsync(TabId tab, FormatCommand command)
    {
        this.Commands.Add((tab, command));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task InsertTableAsync(TabId tab, TableSize size)
    {
        this.Tables.Add((tab, size));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ShowAsync(TabId tab, DocumentVersion version, HtmlFragment body) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task ShowMapAsync(TabId tab, TextVersion version, LivePreviewMap map) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task ShowProblemsAsync(TabId tab, TextVersion version, ImmutableArray<SyntaxProblem> problems)
    {
        this.Problems.Add((tab, version, problems));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ToggleProblemListAsync(TabId tab)
    {
        this.ProblemLists.Add(tab);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ShowHeadingsAsync(TabId tab, OutlineHeading[] headings) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task RevealAsync(TabId tab, SourceOffset position) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task ShowLinkPreviewAsync(PreviewRequest request, LinkPreview? preview)
    {
        this.Previews.Add((request, preview));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ShowSpellingAsync(SpellingRequest request, SpellingAdvice advice)
    {
        this.Spellings.Add((request, advice));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ShowMisspelledAsync(SpellingRequest request, ImmutableArray<SpelledWord> misspelled)
    {
        this.Misspellings.Add((request, misspelled));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task LoadAsync(TabSnapshot tab, PageMode mode, EditHistory? history)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this.Loads.Add((tab.Id, history));
        return this.Loading;
    }

    /// <inheritdoc/>
    public Task SelectAsync(TabId tab, PageMode mode)
    {
        this.Selected.Add(tab);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task InsertTextAsync(TabId tab, string text)
    {
        this.Inserted.Add((tab, text, false));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task InsertBlocksAsync(TabId tab, string text)
    {
        this.Inserted.Add((tab, text, true));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task InsertImageAsync(TabId tab, string markdown)
    {
        this.Images.Add((tab, markdown));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task CloseAsync(TabId tab) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task FlushAsync(TabId tab, bool withHistory) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task<bool> PrepareToPrintAsync(string title, HtmlFragment body) => Task.FromResult(false);

    /// <inheritdoc/>
    public Task<bool> PrepareToPrintTextAsync(string title, string text) => Task.FromResult(false);

    /// <inheritdoc/>
    public Task CopyRichTextAsync(HtmlFragment body) => Task.CompletedTask;

    /// <inheritdoc/>
    public bool ShowPrintDialog() => false;

    /// <inheritdoc/>
    public Task<bool> PrintToPdfAsync(DocumentPath target, PdfPageSetup page) => Task.FromResult(false);
}
