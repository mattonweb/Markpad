namespace Markpad.Adapter.Spelling.Services;

using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

/// <summary>
/// Windows' <c>ISpellChecker</c>, through <c>Check</c>, <c>Suggest</c> and <c>Add</c>. The method before them keeps its
/// place in the interface's table with an untyped argument; those after them are never called, so they are left out.
/// </summary>
[ComImport]
[SupportedOSPlatform("windows")]
[Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISpellChecker
{
    /// <summary>
    /// Keeps <c>get_LanguageTag</c>'s place.
    /// </summary>
    /// <param name="languageTag">Unused: the language.</param>
    void GetLanguageTag(out IntPtr languageTag);

    /// <summary>
    /// Finds the spelling errors in a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="errors">The errors found.</param>
    void Check([MarshalAs(UnmanagedType.LPWStr)] string text, out IEnumSpellingError errors);

    /// <summary>
    /// Gets the words to suggest for a word.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="suggestions">The suggestions, best first.</param>
    void Suggest([MarshalAs(UnmanagedType.LPWStr)] string word, out IEnumString suggestions);

    /// <summary>
    /// Adds a word to the user's dictionary for the language.
    /// </summary>
    /// <param name="word">The word.</param>
    void Add([MarshalAs(UnmanagedType.LPWStr)] string word);
}
