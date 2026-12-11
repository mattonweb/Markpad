namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Turns Windows' shell items, which the Open and Save dialogs work in, into paths and back.
/// </summary>
internal static class ShellItems
{
    /// <summary>
    /// <c>SIGDN_FILESYSPATH</c>: a shell item's name as a file-system path.
    /// </summary>
    private const uint FileSystemPath = 0x80058000;

    /// <summary>
    /// <c>IID_IShellItem</c>.
    /// </summary>
    private static readonly Guid ItemInterface = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");

    /// <summary>
    /// Reads a shell item's file-system path.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The path.</returns>
    public static string PathOf(IShellItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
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

    /// <summary>
    /// Makes the shell item of a folder on disk, which the caller releases.
    /// </summary>
    /// <param name="folder">The folder's path.</param>
    /// <returns>The item, or <see langword="null"/> when the folder is not there.</returns>
    public static IShellItem? FolderAt(string folder)
    {
        try
        {
            NativeMethods.SHCreateItemFromParsingName(folder, IntPtr.Zero, ItemInterface, out IShellItem item);
            return item;
        }
        catch (COMException)
        {
            return null;
        }
    }
}
