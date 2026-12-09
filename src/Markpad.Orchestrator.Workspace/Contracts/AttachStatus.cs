namespace Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// How saving a pasted image, or linking a dropped file, went (PRD IMG-9, IMG-11).
/// </summary>
public enum AttachStatus
{
    /// <summary>
    /// The image was saved in the attachment folder, or the file was linked where it is, and the outcome holds the link.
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
