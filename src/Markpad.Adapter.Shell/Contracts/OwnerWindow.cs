namespace Markpad.Adapter.Shell.Contracts;

using System;

/// <summary>
/// The native handle of the window a dialog belongs to, which it stays in front of and disables while it is open.
/// </summary>
public readonly record struct OwnerWindow
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OwnerWindow"/> class.
    /// </summary>
    /// <param name="handle">The window's handle.</param>
    /// <exception cref="ArgumentException">The handle is zero.</exception>
    public OwnerWindow(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            throw new ArgumentException("A window's handle is never zero.", nameof(handle));
        }

        this.Handle = handle;
    }

    /// <summary>
    /// Gets the handle.
    /// </summary>
    public IntPtr Handle { get; }
}
