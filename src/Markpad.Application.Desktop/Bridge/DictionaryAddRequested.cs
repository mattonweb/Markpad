namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Spelling.Contracts;

/// <summary>
/// The user chose Add to dictionary for a misspelled word in the page's right-click menu (PRD EDIT-15).
/// </summary>
internal sealed record DictionaryAddRequested : PageMessage
{
    /// <summary>
    /// Gets the word.
    /// </summary>
    required public SpelledWord Word { get; init; }
}
