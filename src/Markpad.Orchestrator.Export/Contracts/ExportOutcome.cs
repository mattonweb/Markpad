namespace Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// The result of an export.
/// </summary>
public sealed record ExportOutcome
{
    /// <summary>
    /// Gets how the export went.
    /// </summary>
    required public ExportStatus Status { get; init; }

    /// <summary>
    /// Gets the number of local images embedded or copied.
    /// </summary>
    required public int ImagesIncluded { get; init; }

    /// <summary>
    /// Gets the number of local images that were missing or could not be read, which the export shows as a note or
    /// leaves as the document's own link.
    /// </summary>
    required public int ImagesMissing { get; init; }
}
