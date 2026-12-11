namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Prints the selected tab, exports it as PDF (PRD EXP-4, PLAIN-5), and copies it as rich text (PRD EXP-5). Each
/// shows a Markdown tab as Read mode renders it, whatever mode it is in, in light colors, as paper, documents and email
/// are white. Printing shows a plain-text tab as its text in the editor's font; a rich-text copy is only of Markdown.
/// The page also makes a rich-text copy of a selection in Read mode, which this writes to the clipboard as well, and
/// the file of a diagram the user saves from the viewer (PRD NAV-5), which this asks where to save.
/// </summary>
internal sealed partial class PrintViewModel : ObservableObject
{
    /// <summary>
    /// Holds the tabs and their text.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// The window's services, and what flushes the page's last edits.
    /// </summary>
    private readonly WindowParts _parts;

    /// <summary>
    /// The tab strip, which says which tab is selected, and the notice bar, which says how a PDF export went.
    /// </summary>
    private readonly WindowBars _bars;

    /// <summary>
    /// The document page, which lays out the print copy and prints it.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Renders the tab's text as Read mode shows it.
    /// </summary>
    private readonly DocumentRenderer _renderer;

    /// <summary>
    /// Whether a print or an export is under way; the page has one print copy, so they take turns.
    /// </summary>
    private bool _busy;

    /// <summary>
    /// The name of the tab the page is copying as rich text, which the notice bar says was copied.
    /// </summary>
    private string _copying = string.Empty;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintViewModel"/> class.
    /// </summary>
    /// <param name="workspace">Holds the tabs and their text.</param>
    /// <param name="parts">The window's services, and what flushes the page's last edits.</param>
    /// <param name="bars">The tab strip and the notice bar.</param>
    /// <param name="page">The document page.</param>
    /// <param name="renderer">Renders the tab's text as Read mode shows it.</param>
    public PrintViewModel(
        IWorkspace workspace,
        WindowParts parts,
        WindowBars bars,
        IDocumentPage page,
        DocumentRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(renderer);
        this._workspace = workspace;
        this._parts = parts;
        this._bars = bars;
        this._page = page;
        this._renderer = renderer;
        bars.Tabs.SelectionChanged += (_, _) => this.NotifyCommands();
        page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Private Methods

    /// <summary>
    /// Shows the print dialog for the selected tab, with its preview.
    /// </summary>
    /// <returns>A task that completes when the dialog is shown or the notice says why not.</returns>
    [RelayCommand(CanExecute = nameof(CanPrint))]
    private async Task PrintAsync()
    {
        this.Begin();
        try
        {
            TabSnapshot? snapshot = await this.FlushSelectedAsync().ConfigureAwait(true);
            if (snapshot is null)
            {
                return;
            }

            string name = this.NameOf(snapshot);
            if (!await this.PrepareAsync(snapshot).ConfigureAwait(true))
            {
                this._bars.Notice.Show($"Markpad could not print {name}: the page did not finish laying it out.");
            }
            else if (!this._page.ShowPrintDialog())
            {
                this._bars.Notice.Show($"Markpad could not print {name}: the page cannot print yet.");
            }
        }
        finally
        {
            this.End();
        }
    }

    /// <summary>
    /// Exports the selected tab as PDF, asking where first.
    /// </summary>
    /// <returns>A task that completes when the notice says how the export went.</returns>
    [RelayCommand(CanExecute = nameof(CanPrint))]
    private async Task ExportPdfAsync()
    {
        this.Begin();
        try
        {
            await this.ExportSelectedAsync().ConfigureAwait(true);
        }
        finally
        {
            this.End();
        }
    }

    /// <summary>
    /// Has the page copy the selected Markdown tab as rich text, as Read mode renders it. The page answers with the
    /// copy, which <see cref="OnPageMessage"/> writes to the clipboard.
    /// </summary>
    /// <returns>A task that completes when the page has the tab.</returns>
    [RelayCommand(CanExecute = nameof(CanPrint))]
    private async Task CopyRichTextAsync()
    {
        TabSnapshot? snapshot = await this.FlushSelectedAsync().ConfigureAwait(true);
        if (snapshot is null || !DocumentKinds.IsMarkdown(snapshot.Mode))
        {
            return;
        }

        this._copying = this.NameOf(snapshot);
        RenderedDocument document = await this.RenderAsync(snapshot).ConfigureAwait(true);
        await this._page.CopyRichTextAsync(document.Body).ConfigureAwait(true);
    }

    /// <summary>
    /// Writes a rich-text copy the page made to the clipboard, and says so when it is of the whole tab; and saves a
    /// diagram's file the page made.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The page's message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        if (message is RichTextCopied copied)
        {
            _ = this.WriteRichTextAsync(copied);
        }
        else if (message is DiagramSaveRequested diagram)
        {
            _ = this.SaveDiagramAsync(diagram);
        }
    }

    /// <summary>
    /// Asks where to save a diagram's file, suggesting a name after its tab's file, in that file's folder, and saves
    /// it.
    /// </summary>
    /// <param name="diagram">The diagram's file.</param>
    /// <returns>A task that completes when the notice says how the save went, or the user cancels.</returns>
    private async Task SaveDiagramAsync(DiagramSaveRequested diagram)
    {
        if (diagram.Content.Length == 0)
        {
            this._bars.Notice.Show("Markpad could not save the diagram: the page could not draw it.");
            return;
        }

        TabSnapshot? tab = this._workspace.Tabs.FirstOrDefault(snapshot => snapshot.Id == diagram.Tab);
        string document = tab is null ? "Untitled" : Path.GetFileNameWithoutExtension(this.NameOf(tab));
        string suggested = document + (diagram.Format == DiagramFormat.Png ? " diagram.png" : " diagram.svg");
        DocumentPath? target = await this._parts.Window
            .PickDiagramTargetAsync(suggested, Path.GetDirectoryName(tab?.Path?.Value), diagram.Format)
            .ConfigureAwait(true);
        if (target is DocumentPath file)
        {
            await this._parts.Exporter.SaveDiagramAsync(diagram.Content, file, this._bars.Notice).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Writes a rich-text copy to the clipboard.
    /// </summary>
    /// <param name="copied">The copy.</param>
    /// <returns>A task that completes when the clipboard holds it, or the notice says it could not be made.</returns>
    private async Task WriteRichTextAsync(RichTextCopied copied)
    {
        if (copied.Html.Length == 0)
        {
            if (copied.IsDocument)
            {
                this._bars.Notice.Show($"Markpad could not copy {this._copying}: the page could not make the copy.");
            }

            return;
        }

        await this._parts.Window.CopyRichTextAsync(copied.Html, copied.Text).ConfigureAwait(true);
        if (copied.IsDocument)
        {
            this._bars.Notice.Show($"Copied {this._copying} as rich text.");
        }
    }

    /// <summary>
    /// Asks where to export the selected tab as PDF, lays it out, writes it, and says how it went.
    /// </summary>
    /// <returns>A task that completes when the notice says how the export went.</returns>
    private async Task ExportSelectedAsync()
    {
        TabSnapshot? snapshot = await this.FlushSelectedAsync().ConfigureAwait(true);
        if (snapshot is null)
        {
            return;
        }

        string suggested = Path.GetFileNameWithoutExtension(this.NameOf(snapshot)) + ".pdf";
        DocumentPath? target = await this._parts.Window
            .PickPdfTargetAsync(suggested, Path.GetDirectoryName(snapshot.Path?.Value))
            .ConfigureAwait(true);
        if (target is not DocumentPath pdf)
        {
            return;
        }

        string name = Path.GetFileName(pdf.Value);
        if (!await this.PrepareAsync(snapshot).ConfigureAwait(true))
        {
            this._bars.Notice.Show($"Markpad could not export {name}: the page did not finish laying it out.");
            return;
        }

        AppSettings settings = this._parts.Settings.Current;
        PdfPageSetup page = PdfPageSetup.Of(settings.PdfPaper, settings.PdfMargins, RegionInfo.CurrentRegion.IsMetric);
        if (await this._page.PrintToPdfAsync(pdf, page).ConfigureAwait(true))
        {
            this._bars.Notice.ShowExported($"Exported {name}.", pdf);
        }
        else
        {
            this._bars.Notice.Show($"Markpad could not export {name}: the system refused to write it.");
        }
    }

    /// <summary>
    /// Has the page lay a tab out in its print copy: a Markdown tab rendered as Read mode shows it, titled after its
    /// file's name without the extension, and any other tab as its text, titled with its file's whole name.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns><see langword="true"/> when the print copy is ready.</returns>
    private async Task<bool> PrepareAsync(TabSnapshot tab)
    {
        if (!DocumentKinds.IsMarkdown(tab.Mode))
        {
            string text = (tab.Text ?? SessionText.Empty).Value;
            return await this._page.PrepareToPrintTextAsync(this.NameOf(tab), text).ConfigureAwait(true);
        }

        RenderedDocument document = await this.RenderAsync(tab).ConfigureAwait(true);
        string title = Path.GetFileNameWithoutExtension(this.NameOf(tab));
        return await this._page.PrepareToPrintAsync(title, document.Body).ConfigureAwait(true);
    }

    /// <summary>
    /// Renders a Markdown tab as Read mode shows it.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns>The rendered document.</returns>
    private async Task<RenderedDocument> RenderAsync(TabSnapshot tab)
    {
        DocumentLocation? location = tab.Path is DocumentPath path ? new DocumentLocation(path.Value) : null;
        return await this._renderer.RenderAsync(location, tab.Text ?? SessionText.Empty).ConfigureAwait(true);
    }

    /// <summary>
    /// Flushes the page's last edits to the selected tab, so the print has them.
    /// </summary>
    /// <returns>The selected tab's snapshot with them, or <see langword="null"/> when no tab is selected.</returns>
    private async Task<TabSnapshot?> FlushSelectedAsync()
    {
        if (this._bars.Tabs.SelectedTab is not { } tab)
        {
            return null;
        }

        await this._parts.Presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        return this._workspace.Tabs.FirstOrDefault(snapshot => snapshot.Id == tab.Id);
    }

    /// <summary>
    /// Gets a tab's name as the tab strip shows it: its file's name, or its untitled name.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The name.</returns>
    private string NameOf(TabSnapshot tab)
    {
        return this._bars.Tabs.Find(tab.Id)?.Name ?? "Untitled";
    }

    /// <summary>
    /// Gets whether a print or an export can start: a tab is selected and none is under way.
    /// </summary>
    /// <returns><see langword="true"/> when one can start.</returns>
    private bool CanPrint()
    {
        return !this._busy && this._bars.Tabs.SelectedTab is not null;
    }

    /// <summary>
    /// Marks a print or an export as under way.
    /// </summary>
    private void Begin()
    {
        this._busy = true;
        this.NotifyCommands();
    }

    /// <summary>
    /// Marks a print or an export as finished.
    /// </summary>
    private void End()
    {
        this._busy = false;
        this.NotifyCommands();
    }

    /// <summary>
    /// Updates which commands can run.
    /// </summary>
    private void NotifyCommands()
    {
        this.PrintCommand.NotifyCanExecuteChanged();
        this.ExportPdfCommand.NotifyCanExecuteChanged();
        this.CopyRichTextCommand.NotifyCanExecuteChanged();
    }

    #endregion Private Methods
}
