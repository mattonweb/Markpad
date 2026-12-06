namespace Markpad.Adapter.Shell.Services;

using System;

/// <summary>
/// Makes the Windows calls through <see cref="NativeMethods"/>.
/// </summary>
internal sealed class NativeShell : INativeShell
{
    /// <inheritdoc/>
    public void NotifyAssociationsChanged()
    {
        NativeMethods.SHChangeNotify(
            NativeMethods.AssociationsChanged,
            NativeMethods.ItemLists,
            IntPtr.Zero,
            IntPtr.Zero);
    }

    /// <inheritdoc/>
    public void AllowForeground()
    {
        _ = NativeMethods.AllowSetForegroundWindow(NativeMethods.AnyProcess);
    }

    /// <inheritdoc/>
    public bool RegisterRestart()
    {
        return NativeMethods.RegisterApplicationRestart(IntPtr.Zero, NativeMethods.UpdateOrRestartOnly) == 0;
    }
}
