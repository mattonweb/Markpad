namespace Markpad.Application.Desktop.Services;

using System;
using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Export.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Exports the shown tab to HTML off the user-interface thread, and saves a diagram the viewer made (PRD NAV-5), and
/// says how each went on the notice bar.
/// </summary>
internal sealed class DocumentExporter
{
    /// <summary>
    /// Exports documents.
    /// </summary>
    private readonly IHtmlExporter _exporter;

    /// <summary>
    /// Gives the settings in effect, which say whether remote images load.
    /// </summary>
    private readonly ISettingsStore _settings;

    /// <summary>
    /// Writes a diagram's file.
    /// </summary>
    private readonly IFileWriter _writer;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentExporter"/> class.
    /// </summary>
    /// <param name="exporter">Exports documents.</param>
    /// <param name="settings">Gives the settings in effect, which say whether remote images load.</param>
    /// <param name="writer">Writes a diagram's file.</param>
    public DocumentExporter(IHtmlExporter exporter, ISettingsStore settings, IFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(exporter);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(writer);
        this._exporter = exporter;
        this._settings = settings;
        this._writer = writer;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Exports a tab's text. Remote images stay links when they load on screen, and are left out when they do not.
    /// </summary>
    /// <param name="tab">The tab, loaded.</param>
    /// <param name="target">Where to export it, and in which form.</param>
    /// <param name="notice">The notice bar, which says how the export went and offers to open what it wrote.</param>
    /// <returns>A task that completes when the notice bar says how the export went.</returns>
    public async Task ExportAsync(TabSnapshot tab, ExportTarget target, NoticeBarViewModel notice)
    {
        ArgumentNullException.ThrowIfNull(tab);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(notice);
        ExportRequest request = new ExportRequest
        {
            Text = tab.Text ?? SessionText.Empty,
            Source = tab.Path,
            Target = target.Path,
            Form = target.Form,
            AllowRemoteImages = this._settings.Current.AllowRemoteImages,
        };
        ExportOutcome outcome = await Task.Run(() => this._exporter.ExportAsync(request)).ConfigureAwait(true);
        string message = NoticeFor(outcome, Path.GetFileName(target.Path.Value));
        if (outcome.Status == ExportStatus.Exported)
        {
            notice.ShowExported(message, target.Path);
        }
        else
        {
            notice.Show(message);
        }
    }

    /// <summary>
    /// Saves a diagram's file, which the page made, off the user-interface thread.
    /// </summary>
    /// <param name="content">The file's bytes.</param>
    /// <param name="target">Where to save it.</param>
    /// <param name="notice">The notice bar, which says how the save went and offers to open what it wrote.</param>
    /// <returns>A task that completes when the notice bar says how the save went.</returns>
    public async Task SaveDiagramAsync(byte[] content, DocumentPath target, NoticeBarViewModel notice)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(notice);
        string name = Path.GetFileName(target.Value);
        bool written = await Task.Run(() => this._writer.WriteAsync(target, content)).ConfigureAwait(true);
        if (written)
        {
            notice.ShowExported($"Saved {name}.", target);
        }
        else
        {
            notice.Show($"Markpad could not save {name}: the system refused to write it.");
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Says how an export went.
    /// </summary>
    /// <param name="outcome">The export's outcome.</param>
    /// <param name="name">The HTML file's name.</param>
    /// <returns>The notice.</returns>
    private static string NoticeFor(ExportOutcome outcome, string name)
    {
        string missing = outcome.ImagesMissing switch
        {
            0 => string.Empty,
            1 => " One image was not found, so the export shows a note in its place.",
            _ => $" {outcome.ImagesMissing} images were not found, so the export shows a note in their place.",
        };
        return outcome.Status switch
        {
            ExportStatus.Exported => $"Exported {name}." + missing,
            ExportStatus.SameAsSource => $"Markpad did not export to {name}: that is the document's own file.",
            _ => $"Markpad could not export {name}: the system refused to write it.",
        };
    }

    #endregion Private Methods
}
