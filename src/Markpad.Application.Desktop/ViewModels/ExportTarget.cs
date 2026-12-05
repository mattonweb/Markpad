namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// Where the user chose to export a document, and in which form.
/// </summary>
internal sealed record ExportTarget
{
    /// <summary>
    /// Gets the HTML file to write.
    /// </summary>
    required public DocumentPath Path { get; init; }

    /// <summary>
    /// Gets the form, from the file type the user chose in the Save dialog.
    /// </summary>
    required public ExportForm Form { get; init; }
}
