namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Windows' <c>IShellItem</c>, through <c>GetDisplayName</c>, which gives a chosen file's path. The methods before it
/// keep their places in the interface's table with untyped arguments.
/// </summary>
[ComImport]
[Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem
{
    /// <summary>
    /// Keeps <c>BindToHandler</c>'s place.
    /// </summary>
    /// <param name="context">Unused: the binding context.</param>
    /// <param name="handler">Unused: the handler's kind.</param>
    /// <param name="interfaceId">Unused: the interface asked for.</param>
    /// <param name="result">Unused: the handler made.</param>
    void BindToHandler(IntPtr context, IntPtr handler, IntPtr interfaceId, out IntPtr result);

    /// <summary>
    /// Keeps <c>GetParent</c>'s place.
    /// </summary>
    /// <param name="parent">Unused.</param>
    void GetParent(out IntPtr parent);

    /// <summary>
    /// Gets the item's name in a form, here its file-system path.
    /// </summary>
    /// <param name="form">The form, a <c>SIGDN</c> value.</param>
    /// <param name="name">The name, which the caller frees with <c>CoTaskMemFree</c>.</param>
    void GetDisplayName(uint form, out IntPtr name);
}
