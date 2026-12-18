namespace Markpad.Adapter.Spelling.Services;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

/// <summary>
/// Windows' <c>ISpellCheckerFactory</c>, which makes a spell checker for a language. The method before the two Markpad
/// calls keeps its place in the interface's table with an untyped argument.
/// </summary>
[ComImport]
[SupportedOSPlatform("windows")]
[Guid("8E018A9D-2415-4677-BF08-794EA61F94BB")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISpellCheckerFactory
{
    /// <summary>
    /// Keeps <c>get_SupportedLanguages</c>'s place.
    /// </summary>
    /// <param name="languages">Unused: the languages.</param>
    void GetSupportedLanguages(out IntPtr languages);

    /// <summary>
    /// Says whether Windows can check a language.
    /// </summary>
    /// <param name="languageTag">The language.</param>
    /// <param name="supported">Nonzero when it can.</param>
    void IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag, out int supported);

    /// <summary>
    /// Makes a spell checker for a language.
    /// </summary>
    /// <param name="languageTag">The language.</param>
    /// <param name="checker">The checker.</param>
    void CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag, out ISpellChecker checker);
}
