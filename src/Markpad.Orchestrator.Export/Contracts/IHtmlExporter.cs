namespace Markpad.Orchestrator.Export.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Exports a document to HTML that looks like the rendered view and works offline, in plain .NET code with no window
/// or browser (PRD EXP-1 to EXP-3, docs/SDD.md section 2).
/// </summary>
public interface IHtmlExporter
{
    /// <summary>
    /// Renders the document and writes the export. Rendering runs on the calling thread, so a window calls this off
    /// its user-interface thread.
    /// </summary>
    /// <param name="request">What to export, and where.</param>
    /// <param name="cancellationToken">A token that cancels the export before its next file is written.</param>
    /// <returns>How the export went.</returns>
    Task<ExportOutcome> ExportAsync(ExportRequest request, CancellationToken cancellationToken = default);
}
