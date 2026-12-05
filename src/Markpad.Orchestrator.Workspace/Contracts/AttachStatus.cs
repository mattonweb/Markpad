namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How saving a pasted or dropped image went (PRD IMG-9).
/// </summary>
public enum AttachStatus
{
    /// <summary>
    /// The image is in the attachment folder, and the outcome holds its Markdown.
    /// </summary>
    Attached,

    /// <summary>
    /// The tab has no file yet, so there is no folder to save the image beside it.
    /// </summary>
    Untitled,

    /// <summary>
    /// The dropped file's name does not end in an image type Markpad shows.
    /// </summary>
    NotAnImage,

    /// <summary>
    /// The image is larger than 50 MB.
    /// </summary>
    TooLarge,

    /// <summary>
    /// Windows refused the write, or every numbered name was taken.
    /// </summary>
    Refused,

    /// <summary>
    /// No such tab.
    /// </summary>
    UnknownTab,
}
