namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A tab's text that is not on disk, as the session store keeps it in <c>tabs/&lt;TabId&gt;.json</c>: enough to
/// show the text again and to save it in the file's own format (docs/SDD.md section 5.6).
/// </summary>
public sealed record UnsavedText
{
    /// <summary>
    /// Gets the text.
    /// </summary>
    required public SessionText Text { get; init; }

    /// <summary>
    /// Gets the format the text is saved in, with the ending of each of its line breaks.
    /// </summary>
    required public TextFormat Format { get; init; }
}
