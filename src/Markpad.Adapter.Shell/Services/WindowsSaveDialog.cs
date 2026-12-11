namespace Markpad.Adapter.Shell.Services;

using System;
using System.Linq;
using System.Runtime.InteropServices;
using Markpad.Adapter.Shell.Contracts;
using Microsoft.Extensions.Logging;

/// <summary>
/// Shows Windows' Save dialog through COM, with <c>FOS_FORCESHOWHIDDEN</c> set, so hidden files and folders show
/// whatever File Explorer's setting is (PRD OPEN-12, docs/SDD.md section 12.24).
/// </summary>
internal sealed class WindowsSaveDialog : ISaveDialog
{
    /// <summary>
    /// <c>FOS_OVERWRITEPROMPT</c>, <c>FOS_FORCEFILESYSTEM</c> and <c>FOS_PATHMUSTEXIST</c>: a file on disk, in a
    /// folder that is there, asked about before it is replaced.
    /// </summary>
    internal const uint FileOnDisk = 0x2 | 0x40 | 0x800;

    /// <summary>
    /// <c>CLSID_FileSaveDialog</c>.
    /// </summary>
    private static readonly Guid DialogClass = new Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B");

    /// <summary>
    /// Writes why the dialog could not be shown.
    /// </summary>
    private readonly ILogger<WindowsSaveDialog> _logger;

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowsSaveDialog"/> class.
    /// </summary>
    /// <param name="logger">Writes why the dialog could not be shown.</param>
    public WindowsSaveDialog(ILogger<WindowsSaveDialog> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Gets the dialog's options: its own, with hidden items shown, and a file on disk asked about before it is
    /// replaced.
    /// </summary>
    /// <param name="current">The options the dialog starts with.</param>
    /// <returns>The options to set.</returns>
    public static uint OptionsFor(uint current)
    {
        return current | WindowsOpenDialog.ShowHidden | FileOnDisk;
    }

    /// <summary>
    /// Gets the file type the dialog's place names, or the first type when the place is outside those offered.
    /// </summary>
    /// <param name="request">The request, with the types offered.</param>
    /// <param name="place">The type's place, counted from 1, as Windows counts it.</param>
    /// <returns>The type.</returns>
    public static SaveFileType TypeAt(SaveDialogRequest request, uint place)
    {
        ArgumentNullException.ThrowIfNull(request);
        return place >= 1 && place <= request.Types.Count ? request.Types[(int)place - 1] : request.Types[0];
    }

    /// <inheritdoc/>
    public SaveDialogResult Show(OwnerWindow owner, SaveDialogRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        IFileDialog? dialog = null;
        try
        {
            dialog = Create();
            return Run(dialog, owner, request);
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException or TypeLoadException)
        {
            this._logger.LogWarning(exception, "Windows' Save dialog could not be shown; showing Avalonia's.");
            return SaveDialogResult.Unavailable;
        }
        finally
        {
            if (dialog is not null)
            {
                Marshal.FinalReleaseComObject(dialog);
            }
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes the dialog.
    /// </summary>
    /// <returns>The dialog.</returns>
    private static IFileDialog Create()
    {
        Type type = Type.GetTypeFromCLSID(DialogClass, throwOnError: true)
            ?? throw new TypeLoadException("Windows has no Save dialog class.");
        return Activator.CreateInstance(type) as IFileDialog
            ?? throw new InvalidCastException("Windows' Save dialog is not an IFileDialog.");
    }

    /// <summary>
    /// Sets the dialog up, shows it, and reads the file and type chosen.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="request">What the dialog shows.</param>
    /// <returns>The file and type chosen, or a cancel.</returns>
    /// <exception cref="COMException">The dialog failed.</exception>
    private static SaveDialogResult Run(IFileDialog dialog, OwnerWindow owner, SaveDialogRequest request)
    {
        FileTypeFilter[] types = [.. request.Types.Select(type => new FileTypeFilter(type.Name, type.Patterns))];
        dialog.SetTitle(request.Title);
        dialog.SetFileTypes((uint)types.Length, types);
        dialog.SetFileTypeIndex(1);
        dialog.SetDefaultExtension(request.DefaultExtension);
        dialog.SetFileName(request.SuggestedName);
        OpenIn(dialog, request.Folder);
        dialog.GetOptions(out uint options);
        dialog.SetOptions(OptionsFor(options));
        int shown = dialog.Show(owner.Handle);
        if (shown == WindowsOpenDialog.Cancelled)
        {
            return SaveDialogResult.Cancelled;
        }

        Marshal.ThrowExceptionForHR(shown);
        dialog.GetFileTypeIndex(out uint place);
        dialog.GetResult(out IShellItem item);
        try
        {
            return SaveDialogResult.Chose(new ChosenFile(ShellItems.PathOf(item)), TypeAt(request, place));
        }
        finally
        {
            Marshal.FinalReleaseComObject(item);
        }
    }

    /// <summary>
    /// Opens the dialog in a folder, unless there is none or it is not there, when Windows chooses.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="folder">The folder's path, or <see langword="null"/>.</param>
    private static void OpenIn(IFileDialog dialog, string? folder)
    {
        if (folder is null || ShellItems.FolderAt(folder) is not { } item)
        {
            return;
        }

        try
        {
            dialog.SetFolder(item);
        }
        finally
        {
            Marshal.FinalReleaseComObject(item);
        }
    }

    #endregion
}
