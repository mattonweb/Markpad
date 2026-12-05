namespace Markpad.Adapter.Documents.Configuration;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// What the documents adapter needs from the application that registers it.
/// </summary>
public sealed record DocumentsOptions
{
    /// <summary>
    /// Gets the code page that decodes a file which has no byte-order mark and is not valid UTF-8: the system's
    /// Windows ANSI code page, such as 1252 (PRD OPEN-8).
    /// </summary>
    required public CodePage FallbackCodePage { get; init; }

    /// <summary>
    /// Gets the folder the session store writes to: <c>%LOCALAPPDATA%\Markpad\Session</c> in the application, which
    /// Windows never roams or syncs (PRD SESS-7).
    /// </summary>
    required public FolderPath SessionFolder { get; init; }
}
