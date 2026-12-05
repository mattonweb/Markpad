namespace Markpad.Orchestrator.Export.Entities;

/// <summary>
/// The folder the folder form writes beside the HTML file.
/// </summary>
internal sealed record ExportFolder
{
    /// <summary>
    /// Gets the folder's name, which the HTML's addresses start with.
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets the folder's full path.
    /// </summary>
    required public string Path { get; init; }
}
