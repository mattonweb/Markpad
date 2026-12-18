namespace Markpad.Application.Desktop.Bridge;

using System.Collections.Immutable;
using Markpad.Adapter.Spelling.Contracts;

/// <summary>
/// The page asks which of the words in view are misspelled, so it can underline them (PRD EDIT-15, docs/SDD.md
/// section 12.31). It sends each word once, and only words it has not asked about before.
/// </summary>
internal sealed record WordsCheckRequested : PageMessage
{
    /// <summary>
    /// The most words one request may hold; a longer request is dropped.
    /// </summary>
    public const int MostWords = 2000;

    /// <summary>
    /// Gets the words.
    /// </summary>
    required public ImmutableArray<SpelledWord> Words { get; init; }

    /// <summary>
    /// Gets the request's number, which the answer carries.
    /// </summary>
    required public SpellingRequest Request { get; init; }
}
