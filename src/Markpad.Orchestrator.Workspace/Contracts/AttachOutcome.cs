namespace Markpad.Orchestrator.Workspace.Contracts;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The result of saving a pasted image, or linking a dropped file.
/// </summary>
public sealed record AttachOutcome
{
    /// <summary>
    /// Gets how saving went.
    /// </summary>
    required public AttachStatus Status { get; init; }

    /// <summary>
    /// Gets the file written or linked, when there is one.
    /// </summary>
    public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets the Markdown that shows the image or links the file from the document, such as
    /// <c>![plan](assets/plan.png)</c> or <c>[sowing.pdf](sowing.pdf)</c>, or an empty string when there is none.
    /// </summary>
    public string Markdown { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the Markdown shows an image, which goes on a line of its own, rather than
    /// linking a file, which goes in the text.
    /// </summary>
    public bool IsImage { get; init; }
}
