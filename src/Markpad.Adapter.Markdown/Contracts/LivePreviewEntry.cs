namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One thing Live Preview draws over a stretch of the source text (docs/SDD.md section 4.4). Each kind of entry is a
/// record of its own.
/// </summary>
public abstract record LivePreviewEntry
{
    /// <summary>
    /// Gets the stretch of source text the entry covers.
    /// </summary>
    required public SourceRange Range { get; init; }
}
