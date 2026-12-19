namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// What the window's view model asks of the window itself: dialogs, handing an address to Windows, the clipboard, and
/// closing. The window implements it.
/// </summary>
internal interface IWindowServices
{
    /// <summary>
    /// Asks the user for a Markdown file to open.
    /// </summary>
    /// <returns>The file, or <see langword="null"/> when the user cancels.</returns>
    Task<DocumentLocation?> PickDocumentAsync();

    /// <summary>
    /// Asks the user where to export a document as HTML, and in which form (PRD EXP-1).
    /// </summary>
    /// <param name="suggestedName">The file name the dialog suggests.</param>
    /// <param name="folder">The folder the dialog starts in, or <see langword="null"/> for its own choice.</param>
    /// <returns>The target, or <see langword="null"/> when the user cancels.</returns>
    Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder);

    /// <summary>
    /// Asks the user where to save a tab (PRD SAVE-1).
    /// </summary>
    /// <param name="suggestedName">The file name the dialog suggests.</param>
    /// <param name="folder">The folder the dialog starts in, or <see langword="null"/> for its own choice.</param>
    /// <returns>The file, or <see langword="null"/> when the user cancels.</returns>
    Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder);

    /// <summary>
    /// Asks the user where to export a document as PDF (PRD EXP-4).
    /// </summary>
    /// <param name="suggestedName">The file name the dialog suggests.</param>
    /// <param name="folder">The folder the dialog starts in, or <see langword="null"/> for its own choice.</param>
    /// <returns>The file, or <see langword="null"/> when the user cancels.</returns>
    Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder);

    /// <summary>
    /// Asks the user where to save a diagram from the viewer (PRD NAV-5).
    /// </summary>
    /// <param name="suggestedName">The file name the dialog suggests.</param>
    /// <param name="folder">The folder the dialog starts in, or <see langword="null"/> for its own choice.</param>
    /// <param name="format">The file's type, which the dialog offers.</param>
    /// <returns>The file, or <see langword="null"/> when the user cancels.</returns>
    Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format);

    /// <summary>
    /// Asks the user for an image to insert, which is linked where it is (PRD IMG-11).
    /// </summary>
    /// <param name="folder">The folder the dialog starts in, or <see langword="null"/> for its own choice.</param>
    /// <returns>
    /// The image's path, or <see langword="null"/> when the user cancels or picks a file with no path on this computer.
    /// </returns>
    Task<DocumentPath?> PickImageAsync(string? folder);

    /// <summary>
    /// Asks whether to save a tab's changes before it closes (PRD SESS-4).
    /// </summary>
    /// <param name="name">The tab's name.</param>
    /// <returns>The user's answer.</returns>
    Task<SaveChoice> AskSaveChangesAsync(string name);

    /// <summary>
    /// Shows a link's target and asks the user whether to open it outside Markpad (PRD NAV-3).
    /// </summary>
    /// <param name="target">The address or path, as it will be opened.</param>
    /// <returns>Whether the user chose to open it.</returns>
    Task<bool> ConfirmOpenAsync(string target);

    /// <summary>
    /// Shows the settings window, which edits the settings it is given (PRD UI-2).
    /// </summary>
    /// <param name="editor">The settings window's state.</param>
    /// <returns>How the user closed the window.</returns>
    Task<SettingsChoice> ShowSettingsAsync(SettingsViewModel editor);

    /// <summary>
    /// Opens a web or mail address in the user's default handler.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns>Whether Windows accepted it.</returns>
    Task<bool> LaunchAsync(Uri address);

    /// <summary>
    /// Opens a file in its default app.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>Whether Windows accepted it.</returns>
    Task<bool> LaunchAsync(FilePath path);

    /// <summary>
    /// Opens a folder in the system's file manager: Explorer on Windows.
    /// </summary>
    /// <param name="folder">The folder's path.</param>
    /// <returns>Whether the system accepted it; not when the folder does not exist.</returns>
    Task<bool> OpenFolderAsync(string folder);

    /// <summary>
    /// Puts text on the clipboard, in place of what it held.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the clipboard holds it.</returns>
    Task CopyTextAsync(string text);

    /// <summary>
    /// Puts formatted text on the clipboard as HTML, with its text beside it for programs that take only text, in place
    /// of what the clipboard held (PRD EXP-5).
    /// </summary>
    /// <param name="html">The HTML, with its styles written into each element.</param>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the clipboard holds them.</returns>
    Task CopyRichTextAsync(string html, string text);

    /// <summary>
    /// Quits Markpad as closing its last window does, whatever windows are open: unsaved tabs are kept or asked about,
    /// and the user can stay.
    /// </summary>
    void Quit();
}
