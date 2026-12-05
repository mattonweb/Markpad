namespace Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// The two forms an HTML export takes (PRD EXP-1).
/// </summary>
public enum ExportForm
{
    /// <summary>
    /// One self-contained file, with its images, styles, fonts and scripts embedded.
    /// </summary>
    SingleFile,

    /// <summary>
    /// An HTML file beside a folder, named after it with <c>_files</c> added, that holds its images, fonts and
    /// scripts. The styles stay in the HTML file.
    /// </summary>
    FileAndFolder,
}
