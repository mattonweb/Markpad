namespace Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Shows Windows' Save dialog, with hidden files and folders shown whatever File Explorer's setting is, so a file can
/// be saved into folders such as <c>.github</c> (PRD OPEN-12). Avalonia's own dialog cannot ask for that.
/// </summary>
public interface ISaveDialog
{
    /// <summary>
    /// Shows the dialog over a window and waits until it closes.
    /// </summary>
    /// <param name="owner">The window the dialog belongs to.</param>
    /// <param name="request">The dialog's title, the name and folder it suggests, and the file types it offers.</param>
    /// <returns>The file and type chosen, a cancel, or that the dialog could not be shown.</returns>
    SaveDialogResult Show(OwnerWindow owner, SaveDialogRequest request);
}
