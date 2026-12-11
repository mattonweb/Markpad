namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;
using Markpad.Adapter.Shell.Contracts;
using Microsoft.Extensions.Logging;

/// <summary>
/// Shows Windows' Open dialog through COM, with <c>FOS_FORCESHOWHIDDEN</c> set, so hidden files and folders show
/// whatever File Explorer's setting is (PRD OPEN-12, docs/SDD.md section 7).
/// </summary>
internal sealed class WindowsOpenDialog : IOpenDialog
{
    /// <summary>
    /// <c>FOS_FORCESHOWHIDDEN</c>: show hidden and system items.
    /// </summary>
    internal const uint ShowHidden = 0x10000000;

    /// <summary>
    /// <c>FOS_FORCEFILESYSTEM</c>, <c>FOS_PATHMUSTEXIST</c> and <c>FOS_FILEMUSTEXIST</c>: only an existing file on
    /// disk can be chosen.
    /// </summary>
    internal const uint ExistingFilesOnly = 0x40 | 0x800 | 0x1000;

    /// <summary>
    /// <c>FOS_ALLOWMULTISELECT</c>: Markpad's Open takes one file.
    /// </summary>
    internal const uint ManyFiles = 0x200;

    /// <summary>
    /// <c>CLSID_FileOpenDialog</c>.
    /// </summary>
    private static readonly Guid DialogClass = new Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7");

    /// <summary>
    /// <c>HRESULT_FROM_WIN32(ERROR_CANCELLED)</c>: the dialog was closed without a file.
    /// </summary>
    private static readonly int Cancelled = unchecked((int)0x800704C7);

    /// <summary>
    /// <c>SIGDN_FILESYSPATH</c>: a shell item's name as a file-system path.
    /// </summary>
    private static readonly uint FileSystemPath = 0x80058000;

    /// <summary>
    /// The file types offered, Markdown first, as Avalonia's dialog offered them.
    /// </summary>
    private static readonly FileTypeFilter[] FileTypes =
    [
        new FileTypeFilter("Markdown", "*.md;*.markdown"),
        new FileTypeFilter("All files", "*.*"),
    ];

    /// <summary>
    /// Writes why the dialog could not be shown.
    /// </summary>
    private readonly ILogger<WindowsOpenDialog> _logger;

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowsOpenDialog"/> class.
    /// </summary>
    /// <param name="logger">Writes why the dialog could not be shown.</param>
    public WindowsOpenDialog(ILogger<WindowsOpenDialog> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Gets the dialog's options: its own, with hidden items shown, only existing files, and one file at a time.
    /// </summary>
    /// <param name="current">The options the dialog starts with.</param>
    /// <returns>The options to set.</returns>
    public static uint OptionsFor(uint current)
    {
        return (current | ShowHidden | ExistingFilesOnly) & ~ManyFiles;
    }

    /// <inheritdoc/>
    public OpenDialogResult Show(OwnerWindow owner)
    {
        IFileDialog? dialog = null;
        try
        {
            dialog = Create();
            return Run(dialog, owner);
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException or TypeLoadException)
        {
            this._logger.LogWarning(exception, "Windows' Open dialog could not be shown; showing Avalonia's.");
            return OpenDialogResult.Unavailable;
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
            ?? throw new TypeLoadException("Windows has no Open dialog class.");
        return Activator.CreateInstance(type) as IFileDialog
            ?? throw new InvalidCastException("Windows' Open dialog is not an IFileDialog.");
    }

    /// <summary>
    /// Sets the dialog up, shows it, and reads the file chosen.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The window it belongs to.</param>
    /// <returns>The file chosen or a cancel.</returns>
    /// <exception cref="COMException">The dialog failed.</exception>
    private static OpenDialogResult Run(IFileDialog dialog, OwnerWindow owner)
    {
        dialog.SetTitle("Open");
        dialog.SetFileTypes((uint)FileTypes.Length, FileTypes);
        dialog.GetOptions(out uint options);
        dialog.SetOptions(OptionsFor(options));
        int shown = dialog.Show(owner.Handle);
        if (shown == Cancelled)
        {
            return OpenDialogResult.Cancelled;
        }

        Marshal.ThrowExceptionForHR(shown);
        dialog.GetResult(out IShellItem item);
        try
        {
            return OpenDialogResult.Chose(new ChosenFile(PathOf(item)));
        }
        finally
        {
            Marshal.FinalReleaseComObject(item);
        }
    }

    /// <summary>
    /// Reads a shell item's file-system path.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The path.</returns>
    private static string PathOf(IShellItem item)
    {
        item.GetDisplayName(FileSystemPath, out IntPtr name);
        try
        {
            return Marshal.PtrToStringUni(name) ?? string.Empty;
        }
        finally
        {
            Marshal.FreeCoTaskMem(name);
        }
    }

    #endregion
}
