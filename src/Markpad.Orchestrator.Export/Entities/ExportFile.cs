namespace Markpad.Orchestrator.Export.Entities;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A file the folder form writes beside the HTML file: an image, a font or a script.
/// </summary>
internal sealed record ExportFile
{
    /// <summary>
    /// Gets where the file is written.
    /// </summary>
    required public DocumentPath Path { get; init; }

    /// <summary>
    /// Gets the file's bytes.
    /// </summary>
    required public byte[] Bytes { get; init; }
}
