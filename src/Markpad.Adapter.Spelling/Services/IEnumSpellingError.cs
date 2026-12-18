namespace Markpad.Adapter.Spelling.Services;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

/// <summary>
/// Windows' <c>IEnumSpellingError</c>, the errors <c>Check</c> finds in a text. Markpad checks one word, so it only
/// asks whether there is a first error, and releases it unread.
/// </summary>
[ComImport]
[SupportedOSPlatform("windows")]
[Guid("803E3BD4-2828-4410-8290-418D1D73C762")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumSpellingError
{
    /// <summary>
    /// Gets the next error.
    /// </summary>
    /// <param name="error">The error, an <c>ISpellingError</c>, or nothing when there is none.</param>
    /// <returns><c>S_OK</c> for an error, <c>S_FALSE</c> when there are no more, or a failure.</returns>
    [PreserveSig]
    int Next(out IntPtr error);
}
