namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One place where a data file's text breaks its format's syntax, which the editor underlines (PRD PLAIN-7).
/// </summary>
public sealed record SyntaxProblem
{
    /// <summary>
    /// Gets the text the problem covers, which is empty when the parser names only a place.
    /// </summary>
    required public SourceRange Range { get; init; }

    /// <summary>
    /// Gets what is wrong.
    /// </summary>
    required public ProblemMessage Message { get; init; }
}
