namespace Markpad.Adapter.Settings.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The words <c>settings.json</c> spells each choice with, both ways. The schema lists the same words.
/// </summary>
internal static class SettingChoices
{
    /// <summary>
    /// The open modes by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, OpenMode> OpenModes = new Dictionary<string, OpenMode>
    {
        ["live"] = OpenMode.LivePreview,
        ["read"] = OpenMode.Read,
        ["source"] = OpenMode.Source,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The new-tab modes by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, NewTabMode> NewTabModes = new Dictionary<string, NewTabMode>
    {
        ["markdown"] = NewTabMode.Markdown,
        ["plain"] = NewTabMode.Plain,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The encodings of new files by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, NewFileEncoding> NewFileEncodings =
        new Dictionary<string, NewFileEncoding>
        {
            ["utf8"] = NewFileEncoding.Utf8,
            ["utf8bom"] = NewFileEncoding.Utf8WithByteOrderMark,
            ["utf16le"] = NewFileEncoding.Utf16LittleEndian,
            ["utf16be"] = NewFileEncoding.Utf16BigEndian,
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The line endings of new files by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, NewFileLineEnding> NewFileLineEndings =
        new Dictionary<string, NewFileLineEnding>
        {
            ["crlf"] = NewFileLineEnding.CarriageReturnLineFeed,
            ["lf"] = NewFileLineEnding.LineFeed,
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The themes by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, ThemeChoice> Themes = new Dictionary<string, ThemeChoice>
    {
        ["system"] = ThemeChoice.System,
        ["light"] = ThemeChoice.Light,
        ["dark"] = ThemeChoice.Dark,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The PDF papers by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, PdfPaper> PdfPapers = new Dictionary<string, PdfPaper>
    {
        ["automatic"] = PdfPaper.Automatic,
        ["a4"] = PdfPaper.A4,
        ["letter"] = PdfPaper.Letter,
        ["legal"] = PdfPaper.Legal,
        ["a5"] = PdfPaper.A5,
        ["a3"] = PdfPaper.A3,
        ["b5"] = PdfPaper.B5,
        ["tabloid"] = PdfPaper.Tabloid,
        ["custom"] = PdfPaper.Custom,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The PDF margins by their words.
    /// </summary>
    public static readonly FrozenDictionary<string, PdfMargins> PdfMarginChoices = new Dictionary<string, PdfMargins>
    {
        ["normal"] = PdfMargins.Normal,
        ["narrow"] = PdfMargins.Narrow,
        ["wide"] = PdfMargins.Wide,
        ["custom"] = PdfMargins.Custom,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Gets the word for a choice.
    /// </summary>
    /// <typeparam name="TChoice">The choice's type.</typeparam>
    /// <param name="choices">The choices by their words.</param>
    /// <param name="choice">The choice.</param>
    /// <returns>The word.</returns>
    public static string WordFor<TChoice>(FrozenDictionary<string, TChoice> choices, TChoice choice)
        where TChoice : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.First(pair => EqualityComparer<TChoice>.Default.Equals(pair.Value, choice)).Key;
    }
}
