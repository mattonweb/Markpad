namespace Markpad.Orchestrator.Export.Entities;

/// <summary>
/// The pieces of an exported page, each already encoded for where it goes.
/// </summary>
internal sealed record PageParts
{
    /// <summary>
    /// Gets the page's title, as plain text.
    /// </summary>
    required public string Title { get; init; }

    /// <summary>
    /// Gets the style sheet, ready to go inside a <c>style</c> element.
    /// </summary>
    required public string Style { get; init; }

    /// <summary>
    /// Gets the rendered document's HTML, with its image addresses rewritten.
    /// </summary>
    required public string Body { get; init; }

    /// <summary>
    /// Gets the <c>script</c> elements, in the order they run.
    /// </summary>
    required public string Scripts { get; init; }
}
