namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The kinds of callout, written <c>&gt; [!kind]</c>: Obsidian's 13 types, and GitHub's <c>important</c> and
/// <c>caution</c>, which keep GitHub's look (PRD OBS-4). Each alias Obsidian accepts maps to one of these, and an
/// unknown kind renders as a note.
/// </summary>
public enum CalloutKind
{
    /// <summary>
    /// A note, and any kind Markpad does not know.
    /// </summary>
    Note,

    /// <summary>
    /// An abstract, also written <c>summary</c> or <c>tldr</c>.
    /// </summary>
    Abstract,

    /// <summary>
    /// Information.
    /// </summary>
    Info,

    /// <summary>
    /// Something to do.
    /// </summary>
    Todo,

    /// <summary>
    /// A tip, also written <c>hint</c>.
    /// </summary>
    Tip,

    /// <summary>
    /// GitHub's important alert.
    /// </summary>
    Important,

    /// <summary>
    /// A success, also written <c>check</c> or <c>done</c>.
    /// </summary>
    Success,

    /// <summary>
    /// A question, also written <c>help</c> or <c>faq</c>.
    /// </summary>
    Question,

    /// <summary>
    /// A warning, also written <c>attention</c>.
    /// </summary>
    Warning,

    /// <summary>
    /// GitHub's caution alert.
    /// </summary>
    Caution,

    /// <summary>
    /// A failure, also written <c>fail</c> or <c>missing</c>.
    /// </summary>
    Failure,

    /// <summary>
    /// A danger, also written <c>error</c>.
    /// </summary>
    Danger,

    /// <summary>
    /// A bug.
    /// </summary>
    Bug,

    /// <summary>
    /// An example.
    /// </summary>
    Example,

    /// <summary>
    /// A quotation, also written <c>cite</c>.
    /// </summary>
    Quote,
}
