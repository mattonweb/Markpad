namespace Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// How an export went.
/// </summary>
public enum ExportStatus
{
    /// <summary>
    /// Every file was written.
    /// </summary>
    Exported,

    /// <summary>
    /// The target is the document's own file, which an export never overwrites.
    /// </summary>
    SameAsSource,

    /// <summary>
    /// A file could not be written. Files already written stay; the HTML file is written last, so it is either the
    /// earlier export or the complete new one.
    /// </summary>
    Refused,
}
