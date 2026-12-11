namespace Markpad.Application.Desktop.Views;

using System;
using System.Linq;
using System.Runtime.Versioning;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Shows an Open or Save dialog that Avalonia's options describe as Windows' own, which shows hidden folders
/// (PRD OPEN-12), and hands back what was chosen in Avalonia's terms.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsPickers
{
    #region Public Methods

    /// <summary>
    /// Shows Windows' Open dialog as the options describe it.
    /// </summary>
    /// <param name="dialog">Windows' Open dialog.</param>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="options">The title and the file types.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one Windows remembers.</param>
    /// <returns>
    /// Whether it was shown, when Avalonia's is shown instead if not; and the path chosen, <see langword="null"/> when
    /// it was cancelled.
    /// </returns>
    public static (bool Shown, string? Path) PickFile(
        IOpenDialog dialog,
        OwnerWindow owner,
        FilePickerOpenOptions options,
        string? folder)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(options);
        DialogFileType[] types = [.. (options.FileTypeFilter ?? []).Select(TypeOf)];
        OpenDialogRequest request = new OpenDialogRequest(options.Title ?? "Open", types) { Folder = folder };
        OpenDialogResult result = dialog.Show(owner, request);
        return (result.Shown, result.File?.Value);
    }

    /// <summary>
    /// Shows Windows' Save dialog as the options describe it.
    /// </summary>
    /// <param name="dialog">Windows' Save dialog.</param>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="options">The title, the name suggested, the extension and the file types.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one Windows remembers.</param>
    /// <returns>
    /// Whether it was shown, when Avalonia's is shown instead if not; and the path and type chosen, both
    /// <see langword="null"/> when it was cancelled.
    /// </returns>
    public static (bool Shown, string? Path, FilePickerFileType? Type) PickTarget(
        ISaveDialog dialog,
        OwnerWindow owner,
        FilePickerSaveOptions options,
        string? folder)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(options);
        FilePickerFileType[] choices = [.. options.FileTypeChoices ?? []];
        DialogFileType[] types = [.. choices.Select(TypeOf)];
        SaveDialogRequest request = new SaveDialogRequest(options.Title ?? "Save As", types)
        {
            SuggestedName = options.SuggestedFileName ?? string.Empty,
            Folder = folder,
            DefaultExtension = options.DefaultExtension ?? string.Empty,
        };
        SaveDialogResult result = dialog.Show(owner, request);
        int place = result.Type is { } type ? Array.IndexOf(types, type) : -1;
        return (result.Shown, result.File?.Value, place < 0 ? null : choices[place]);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets Avalonia's file type as Windows' dialog offers it.
    /// </summary>
    /// <param name="type">Avalonia's file type.</param>
    /// <returns>The type, with its patterns separated by semicolons, or every file when it has none.</returns>
    private static DialogFileType TypeOf(FilePickerFileType type)
    {
        return new DialogFileType(type.Name, string.Join(';', type.Patterns ?? ["*.*"]));
    }

    #endregion Private Methods
}
