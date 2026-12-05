namespace Markpad.Orchestrator.Export.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// What to export, and where.
/// </summary>
public sealed record ExportRequest
{
    /// <summary>
    /// Gets the document's text, with every line ending as <c>\n</c>, as the workspace holds it.
    /// </summary>
    required public SessionText Text { get; init; }

    /// <summary>
    /// Gets the document's file, which relative images resolve against, or <see langword="null"/> for a document
    /// never saved.
    /// </summary>
    public DocumentPath? Source { get; init; }

    /// <summary>
    /// Gets the HTML file to write.
    /// </summary>
    required public DocumentPath Target { get; init; }

    /// <summary>
    /// Gets the form the export takes.
    /// </summary>
    required public ExportForm Form { get; init; }

    /// <summary>
    /// Gets a value indicating whether images on the web stay as links; when <see langword="false"/> they are
    /// replaced with a note, as on screen.
    /// </summary>
    required public bool AllowRemoteImages { get; init; }
}
