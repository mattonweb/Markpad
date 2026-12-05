namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How opening a file went.
/// </summary>
public enum OpenStatus
{
    /// <summary>
    /// The file opened in a new tab.
    /// </summary>
    Opened,

    /// <summary>
    /// The file was already open; its tab is returned.
    /// </summary>
    AlreadyOpen,

    /// <summary>
    /// The file does not exist.
    /// </summary>
    NotFound,

    /// <summary>
    /// The file is larger than 10 MB (PRD OPEN-10).
    /// </summary>
    TooLarge,

    /// <summary>
    /// The file is not text (PRD OPEN-11).
    /// </summary>
    NotText,

    /// <summary>
    /// Windows refused to read the file.
    /// </summary>
    Unreadable,
}
