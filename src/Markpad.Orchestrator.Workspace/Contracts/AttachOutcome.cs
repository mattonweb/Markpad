namespace Markpad.Orchestrator.Workspace.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The result of saving a pasted or dropped image.
/// </summary>
public sealed record AttachOutcome
{
    /// <summary>
    /// Gets how saving went.
    /// </summary>
    required public AttachStatus Status { get; init; }

    /// <summary>
    /// Gets the file written, when it was.
    /// </summary>
    public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets the Markdown that shows the image from the document, such as <c>![plan](assets/plan.png)</c>, or an
    /// empty string when nothing was written.
    /// </summary>
    public string Markdown { get; init; } = string.Empty;
}
