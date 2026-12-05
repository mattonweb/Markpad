namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One replacement in a change set: the text between <see cref="From"/> and <see cref="To"/> in the document before
/// the change set becomes <see cref="Inserted"/>. An insertion has an empty range; a deletion inserts nothing.
/// </summary>
public readonly record struct TextChange
{
    /// <summary>
    /// Gets where the replaced range starts.
    /// </summary>
    required public TextPosition From { get; init; }

    /// <summary>
    /// Gets where the replaced range ends; never before <see cref="From"/>.
    /// </summary>
    required public TextPosition To { get; init; }

    /// <summary>
    /// Gets the text put in the range's place.
    /// </summary>
    required public SessionText Inserted { get; init; }
}
