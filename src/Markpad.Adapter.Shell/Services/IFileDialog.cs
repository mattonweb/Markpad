namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Windows' <c>IFileDialog</c>, through the methods the Open dialog calls. A COM interface's methods are called by
/// their place in its table, so the ones Markpad does not call keep their places with untyped arguments.
/// </summary>
[ComImport]
[Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileDialog
{
    /// <summary>
    /// Shows the dialog and waits until it closes (<c>IModalWindow::Show</c>).
    /// </summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <returns>Zero when a file was chosen, <c>ERROR_CANCELLED</c> as an HRESULT when it was cancelled.</returns>
    [PreserveSig]
    int Show(IntPtr owner);

    /// <summary>
    /// Sets the file types the dialog offers.
    /// </summary>
    /// <param name="count">How many there are.</param>
    /// <param name="types">The types.</param>
    void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray)] FileTypeFilter[] types);

    /// <summary>
    /// Keeps <c>SetFileTypeIndex</c>'s place.
    /// </summary>
    /// <param name="index">Unused.</param>
    void SetFileTypeIndex(uint index);

    /// <summary>
    /// Keeps <c>GetFileTypeIndex</c>'s place.
    /// </summary>
    /// <param name="index">Unused.</param>
    void GetFileTypeIndex(out uint index);

    /// <summary>
    /// Keeps <c>Advise</c>'s place.
    /// </summary>
    /// <param name="events">Unused: the events' handler.</param>
    /// <param name="cookie">Unused: the handler's registration.</param>
    void Advise(IntPtr events, out uint cookie);

    /// <summary>
    /// Keeps <c>Unadvise</c>'s place.
    /// </summary>
    /// <param name="cookie">Unused: the registration to end.</param>
    void Unadvise(uint cookie);

    /// <summary>
    /// Sets the dialog's options, <c>FOS_</c> flags.
    /// </summary>
    /// <param name="options">The flags.</param>
    void SetOptions(uint options);

    /// <summary>
    /// Gets the dialog's options.
    /// </summary>
    /// <param name="options">The flags.</param>
    void GetOptions(out uint options);

    /// <summary>
    /// Keeps <c>SetDefaultFolder</c>'s place.
    /// </summary>
    /// <param name="item">Unused.</param>
    void SetDefaultFolder(IntPtr item);

    /// <summary>
    /// Keeps <c>SetFolder</c>'s place.
    /// </summary>
    /// <param name="item">Unused.</param>
    void SetFolder(IntPtr item);

    /// <summary>
    /// Keeps <c>GetFolder</c>'s place.
    /// </summary>
    /// <param name="item">Unused.</param>
    void GetFolder(out IntPtr item);

    /// <summary>
    /// Keeps <c>GetCurrentSelection</c>'s place.
    /// </summary>
    /// <param name="item">Unused.</param>
    void GetCurrentSelection(out IntPtr item);

    /// <summary>
    /// Keeps <c>SetFileName</c>'s place.
    /// </summary>
    /// <param name="name">Unused.</param>
    void SetFileName(IntPtr name);

    /// <summary>
    /// Keeps <c>GetFileName</c>'s place.
    /// </summary>
    /// <param name="name">Unused.</param>
    void GetFileName(out IntPtr name);

    /// <summary>
    /// Sets the dialog's title.
    /// </summary>
    /// <param name="title">The title.</param>
    void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);

    /// <summary>
    /// Keeps <c>SetOkButtonLabel</c>'s place.
    /// </summary>
    /// <param name="label">Unused.</param>
    void SetOkButtonLabel(IntPtr label);

    /// <summary>
    /// Keeps <c>SetFileNameLabel</c>'s place.
    /// </summary>
    /// <param name="label">Unused.</param>
    void SetFileNameLabel(IntPtr label);

    /// <summary>
    /// Gets the file chosen.
    /// </summary>
    /// <param name="item">The file, as a shell item.</param>
    void GetResult(out IShellItem item);
}
