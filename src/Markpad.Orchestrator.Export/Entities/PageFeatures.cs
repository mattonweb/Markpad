namespace Markpad.Orchestrator.Export.Entities;

/// <summary>
/// What a rendered document holds that needs a script to draw it, so an export carries only the scripts it uses.
/// </summary>
internal sealed record PageFeatures
{
    /// <summary>
    /// Gets a value indicating whether the document has math, which needs KaTeX and its fonts.
    /// </summary>
    required public bool Math { get; init; }

    /// <summary>
    /// Gets a value indicating whether the document has code blocks with a language, which highlight.js colors.
    /// </summary>
    required public bool Code { get; init; }

    /// <summary>
    /// Gets a value indicating whether the document has Mermaid diagrams.
    /// </summary>
    required public bool Diagrams { get; init; }

    /// <summary>
    /// Gets a value indicating whether the export needs the text script, which draws math and colors code.
    /// </summary>
    public bool NeedsTextScript => this.Math || this.Code;
}
