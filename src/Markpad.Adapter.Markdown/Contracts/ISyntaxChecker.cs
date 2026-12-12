namespace Markpad.Adapter.Markdown.Contracts;

using System.Collections.Immutable;

/// <summary>
/// Checks a YAML or TOML file's text against its format's syntax, with the parsers that read front matter, so a file
/// and the same text as a note's front matter are judged alike (PRD PLAIN-7).
/// </summary>
public interface ISyntaxChecker
{
    /// <summary>
    /// Lists where the text breaks the format's syntax. YamlDotNet stops at its first problem, so YAML gives at most
    /// one; Tomlyn reports every problem it finds, and at most <see cref="MostProblems"/> are listed.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="text">The text, with every line break <c>\n</c> alone.</param>
    /// <returns>The problems in document order, or none when the text is valid.</returns>
    ImmutableArray<SyntaxProblem> Check(DataFormat format, string text);

    /// <summary>
    /// Gets the most problems one check lists, so a broken file cannot flood the editor.
    /// </summary>
    static int MostProblems => 100;
}
