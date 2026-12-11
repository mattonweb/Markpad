namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// What a link can scroll to in the shown tab: its headings, and the blocks an identifier names.
/// </summary>
internal sealed record LinkTargets
{
    /// <summary>
    /// Gets the targets of no tab, before one is shown.
    /// </summary>
    public static LinkTargets None { get; } = new LinkTargets { Path = null, Headings = [], Blocks = [] };

    /// <summary>
    /// Gets the shown tab's file, or <see langword="null"/> for one not yet saved.
    /// </summary>
    required public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets the shown tab's headings.
    /// </summary>
    required public OutlineHeading[] Headings { get; init; }

    /// <summary>
    /// Gets the shown tab's blocks that an identifier names.
    /// </summary>
    required public AnchoredBlock[] Blocks { get; init; }
}
