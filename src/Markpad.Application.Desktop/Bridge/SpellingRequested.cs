namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Spelling.Contracts;

/// <summary>
/// The user right-clicked a word the page checks: the page asks whether it is misspelled and what to write instead,
/// for the top of its menu (PRD EDIT-15, docs/SDD.md section 12.31).
/// </summary>
internal sealed record SpellingRequested : PageMessage
{
    /// <summary>
    /// Gets the word.
    /// </summary>
    required public SpelledWord Word { get; init; }

    /// <summary>
    /// Gets the request's number, which the answer carries.
    /// </summary>
    required public SpellingRequest Request { get; init; }
}
