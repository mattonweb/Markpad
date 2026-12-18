namespace Markpad.Adapter.Spelling.Configuration;

using Markpad.Adapter.Spelling.Contracts;

/// <summary>
/// What the spelling adapter needs from the host: the language words are checked in.
/// </summary>
public sealed record SpellingOptions
{
    /// <summary>
    /// Gets the language: in the application, Windows' display language, which WebView2 underlines words in too.
    /// </summary>
    required public LanguageTag Language { get; init; }
}
