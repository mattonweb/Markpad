namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Prints the selected tab, and exports it as PDF (PRD EXP-4, PLAIN-5). Both show a Markdown tab as Read mode renders
/// it, whatever mode it is in, and a plain-text tab as its text in the editor's font: the page lays it out in its print
/// copy, in light colors, and prints that.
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

        if (await this._page.PrintToPdfAsync(pdf).ConfigureAwait(true))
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
    /// file's name without the extension, and a plain-text tab as its text, titled with its file's whole name.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <returns><see langword="true"/> when the print copy is ready.</returns>
    private async Task<bool> PrepareAsync(TabSnapshot tab)
    {
        if (tab.Mode == TabMode.PlainText)
        {
            string text = (tab.Text ?? SessionText.Empty).Value;
            return await this._page.PrepareToPrintTextAsync(this.NameOf(tab), text).ConfigureAwait(true);
        }

        DocumentLocation? location = tab.Path is DocumentPath path ? new DocumentLocation(path.Value) : null;
        RenderedDocument document = await this._renderer
            .RenderAsync(location, tab.Text ?? SessionText.Empty)
            .ConfigureAwait(true);
        string title = Path.GetFileNameWithoutExtension(this.NameOf(tab));
        return await this._page.PrepareToPrintAsync(title, document.Body).ConfigureAwait(true);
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
    }

    #endregion Private Methods
}
