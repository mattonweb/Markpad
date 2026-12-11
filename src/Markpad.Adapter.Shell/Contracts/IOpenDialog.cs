namespace Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Shows Windows' Open dialog for a document, with hidden files and folders shown whatever File Explorer's setting is,
/// so folders such as <c>.github</c> can be opened (PRD OPEN-12). Avalonia's own dialog cannot ask for that.
/// </summary>
public interface IOpenDialog
{
    /// <summary>
    /// Shows the dialog over a window and waits until it closes.
    /// </summary>
    /// <param name="owner">The window the dialog belongs to.</param>
    /// <returns>The file chosen, a cancel, or that the dialog could not be shown.</returns>
    OpenDialogResult Show(OwnerWindow owner);
}
