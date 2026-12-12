namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Tomlyn;
using Tomlyn.Parsing;
using Tomlyn.Syntax;
using YamlDotNet.Core;

/// <summary>
/// Checks YAML with YamlDotNet's parser and TOML with Tomlyn's syntax parser, the two that read front matter.
/// </summary>
/// <remarks>
/// YAML is read as a stream of parser events, as <see cref="YamlFrontMatterReader"/> reads it: the event parser does
/// not recurse, so deeply nested text cannot overflow the stack. TOML is parsed with validation, so a key given twice
/// is a problem too, though Tomlyn looks for one only once the text parses. Tomlyn stops at 64 levels of nesting with
/// an exception that carries no place, which is shown on the first line; and it repeats one error for each unclosed
/// bracket, which is listed once.
/// </remarks>
internal sealed class SyntaxChecker : ISyntaxChecker
{
    #region Private Fields

    /// <summary>
    /// What a TOML file nested past Tomlyn's limit is told.
    /// </summary>
    private const string TooDeep = "Nested more than 64 levels deep, which Markpad cannot read.";

    #endregion Private Fields

    #region Public Methods

    /// <inheritdoc/>
    public ImmutableArray<SyntaxProblem> Check(DataFormat format, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return format == DataFormat.Yaml ? CheckYaml(text) : CheckToml(text);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads YAML to its end, and gives the first problem YamlDotNet throws.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The problem, or none.</returns>
    private static ImmutableArray<SyntaxProblem> CheckYaml(string text)
    {
        using StringReader reader = new StringReader(text);
        try
        {
            Parser parser = new Parser(reader);
            while (parser.MoveNext())
            {
                // Each event is read and dropped: only the problem, if any, matters.
            }

            return [];
        }
        catch (YamlException exception)
        {
            // Expected: a file is often broken while it is typed.
            int from = Clamp(exception.Start.Index, text);
            int to = Math.Max(from, Clamp(exception.End.Index, text));
            return [Problem(text, from, to, YamlMessage(exception.Message))];
        }
    }

    /// <summary>
    /// Parses TOML with validation, and gives its errors.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The problems, or none.</returns>
    private static ImmutableArray<SyntaxProblem> CheckToml(string text)
    {
        DiagnosticsBag diagnostics;
        try
        {
            diagnostics = SyntaxParser.Parse(text, validate: true).Diagnostics;
        }
        catch (TomlException)
        {
            // Expected: only text nested past Tomlyn's limit throws, and the exception names no place.
            return [Problem(text, 0, 0, TooDeep)];
        }

        return
        [
            .. diagnostics
                .Where(static message => message.Kind == DiagnosticMessageKind.Error)
                .Select(message => TomlProblem(text, message))
                .Distinct()
                .Take(ISyntaxChecker.MostProblems),
        ];
    }

    /// <summary>
    /// Makes a problem from one of Tomlyn's errors.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="message">The error.</param>
    /// <returns>The problem.</returns>
    private static SyntaxProblem TomlProblem(string text, DiagnosticMessage message)
    {
        int from = Clamp(message.Span.Offset, text);
        int to = Clamp((long)message.Span.Offset + message.Span.Length, text);
        return Problem(text, from, to, message.Message);
    }

    /// <summary>
    /// Makes a problem. A problem at a place, with no text of its own, covers the rest of its line, so the editor's
    /// underline can be seen; at the end of a line it stays a place.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">Where the problem starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="message">What is wrong.</param>
    /// <returns>The problem.</returns>
    private static SyntaxProblem Problem(string text, int from, int to, string message)
    {
        if (to == from)
        {
            int lineEnd = text.IndexOf('\n', from);
            to = lineEnd < 0 ? text.Length : lineEnd;
        }

        return new SyntaxProblem
        {
            Range = new SourceRange(new SourceOffset(from), new SourceOffset(to)),
            Message = new ProblemMessage(string.IsNullOrWhiteSpace(message) ? "Not valid here." : message.Trim()),
        };
    }

    /// <summary>
    /// Drops the places YamlDotNet writes before its message, as <c>(Line: 6, Col: 3, Idx: 104) - (...): </c>, since
    /// the underline shows the place.
    /// </summary>
    /// <param name="message">The exception's message.</param>
    /// <returns>The message alone.</returns>
    private static string YamlMessage(string message)
    {
        const string Separator = "): ";
        int end = message.StartsWith("(Line:", StringComparison.Ordinal)
            ? message.IndexOf(Separator, StringComparison.Ordinal)
            : -1;
        return end < 0 ? message : message.Substring(end + Separator.Length);
    }

    /// <summary>
    /// Keeps a parser's offset within the text.
    /// </summary>
    /// <param name="offset">The offset.</param>
    /// <param name="text">The text.</param>
    /// <returns>The offset, from 0 to the text's length.</returns>
    private static int Clamp(long offset, string text)
    {
        return (int)Math.Clamp(offset, 0, text.Length);
    }

    #endregion Private Methods
}
