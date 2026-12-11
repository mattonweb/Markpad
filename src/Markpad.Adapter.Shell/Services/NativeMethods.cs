namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// The Windows functions the shell adapter calls. The classic declaration needs no unsafe code, which the
/// source-generated one would, and it alone can hand back a COM interface.
/// </summary>
internal static class NativeMethods
{
    /// <summary>
    /// <c>SHCNE_ASSOCCHANGED</c>: a file type association changed.
    /// </summary>
    public const int AssociationsChanged = 0x08000000;

    /// <summary>
    /// <c>SHCNF_IDLIST</c>: the notice's items are item lists, here none.
    /// </summary>
    public const uint ItemLists = 0;

    /// <summary>
    /// <c>ASFW_ANY</c>: any process may bring a window to the front.
    /// </summary>
    public const int AnyProcess = -1;

    /// <summary>
    /// <c>RESTART_NO_CRASH | RESTART_NO_HANG</c>: restart after an update or a restart only.
    /// </summary>
    public const int UpdateOrRestartOnly = 1 | 2;

    /// <summary>
    /// Tells Explorer something in the shell changed.
    /// </summary>
    /// <param name="eventId">What changed.</param>
    /// <param name="flags">What the items are.</param>
    /// <param name="item1">The first item, or none.</param>
    /// <param name="item2">The second item, or none.</param>
    [DllImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    /// <summary>
    /// Registers the process for restart by Windows.
    /// </summary>
    /// <param name="commandLine">The arguments to restart with, or none.</param>
    /// <param name="flags">When not to restart.</param>
    /// <returns>Zero on success, or an error code.</returns>
    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern int RegisterApplicationRestart(IntPtr commandLine, int flags);

    /// <summary>
    /// Lets another process bring its window to the front.
    /// </summary>
    /// <param name="processId">The process, or <see cref="AnyProcess"/>.</param>
    /// <returns>Nonzero on success.</returns>
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern int AllowSetForegroundWindow(int processId);

    /// <summary>
    /// Makes the shell item of a path, here a folder the Save dialog opens in.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="context">Unused: the binding context.</param>
    /// <param name="interfaceId">The interface asked for, <c>IShellItem</c>.</param>
    /// <param name="item">The item.</param>
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern void SHCreateItemFromParsingName(
        string path,
        IntPtr context,
        [MarshalAs(UnmanagedType.LPStruct)] Guid interfaceId,
        out IShellItem item);
}
