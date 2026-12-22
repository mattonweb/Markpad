namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Names encodings and line endings as editors name them, and lists the encodings the status bar's menu offers
/// (PRD EDIT-9, EDIT-10 and EDIT-16).
/// </summary>
internal static class TextFormats
{
    /// <summary>
    /// The code pages of the older encodings a file can be read in: Windows' own, the East Asian ones, KOI8-R and the
    /// two most common of DOS.
    /// </summary>
    private static readonly ImmutableArray<int> OlderCodePages =
    [
        437, 850, 874, 932, 949, 950, 1250, 1251, 1252, 1253, 1254, 1255, 1256, 1257, 1258, 20866, 54936,
    ];

    #region Public Methods

    /// <summary>
    /// Names an encoding: "UTF-8", "UTF-8 with BOM", "UTF-16 LE", or the code page's own name, such as "Western
    /// European (Windows)". UTF-16 is named by its byte order alone unless it has no byte-order mark, which is rare.
    /// </summary>
    /// <param name="page">The code page.</param>
    /// <param name="byteOrderMark">Whether the file starts with a byte-order mark.</param>
    /// <returns>The name.</returns>
    public static string EncodingName(CodePage page, bool byteOrderMark)
    {
        if (page == CodePage.Utf8)
        {
            return byteOrderMark ? "UTF-8 with BOM" : "UTF-8";
        }

        if (page == CodePage.Utf16LittleEndian || page == CodePage.Utf16BigEndian)
        {
            string name = page == CodePage.Utf16LittleEndian ? "UTF-16 LE" : "UTF-16 BE";
            return byteOrderMark ? name : name + " without BOM";
        }

        Encoding? encoding = CodePagesEncodingProvider.Instance.GetEncoding(page.Value);
        return encoding?.EncodingName ?? string.Create(CultureInfo.CurrentCulture, $"Code page {page.Value}");
    }

    /// <summary>
    /// Names the ending most lines take: "LF", "CR" or "CRLF", which a text with no line break shows, as its first
    /// new line gets it.
    /// </summary>
    /// <param name="endings">The text's line endings.</param>
    /// <returns>The name.</returns>
    public static string LineEndingName(LineEndings endings)
    {
        ArgumentNullException.ThrowIfNull(endings);
        return endings.Predominant switch
        {
            LineEnding.LineFeed => "LF",
            LineEnding.CarriageReturn => "CR",
            _ => "CRLF",
        };
    }

    /// <summary>
    /// Lists the encodings a tab can be saved in: UTF-8, with and without a byte-order mark; UTF-16 in both byte
    /// orders, with one; the system's code page, which Markpad reads a file in when it is not valid UTF-8; and the
    /// tab's own encoding when it is none of these.
    /// </summary>
    /// <param name="current">The tab's format.</param>
    /// <param name="system">The system's code page, such as 1252 on English Windows.</param>
    /// <returns>The options, in the menu's order.</returns>
    public static ImmutableArray<EncodingOption> EncodingOptions(TextFormat? current, CodePage system)
    {
        ImmutableArray<EncodingOption>.Builder options = ImmutableArray.CreateBuilder<EncodingOption>();
        options.Add(Option(CodePage.Utf8, byteOrderMark: false));
        options.Add(Option(CodePage.Utf8, byteOrderMark: true));
        options.Add(Option(CodePage.Utf16LittleEndian, byteOrderMark: true));
        options.Add(Option(CodePage.Utf16BigEndian, byteOrderMark: true));
        if (system != CodePage.Utf8)
        {
            options.Add(Option(system, byteOrderMark: false));
        }

        if (current is not null && !options.Any(option => option.Matches(current)))
        {
            options.Add(Option(current.Encoding, current.ByteOrderMark));
        }

        return options.ToImmutable();
    }

    /// <summary>
    /// Lists the encodings a tab's file can be read in again: UTF-8 and UTF-16, whose byte-order mark is skipped when
    /// the file has one, then the older encodings by name, with the system's and the file's own among them.
    /// </summary>
    /// <param name="current">The encoding the file was last read or saved in.</param>
    /// <param name="system">The system's code page.</param>
    /// <returns>The options, in the menu's order.</returns>
    public static ImmutableArray<EncodingOption> ReopenOptions(CodePage? current, CodePage system)
    {
        ImmutableArray<EncodingOption> unicode =
        [
            Option(CodePage.Utf8, byteOrderMark: false),
            Option(CodePage.Utf16LittleEndian, byteOrderMark: true),
            Option(CodePage.Utf16BigEndian, byteOrderMark: true),
        ];
        return OlderCodePages
            .Select(static page => new CodePage(page))
            .Append(system)
            .Append(current ?? system)
            .Distinct()
            .Where(page => unicode.All(option => option.Encoding != page))
            .Select(static page => Option(page, byteOrderMark: false))
            .OrderBy(static option => option.Name, StringComparer.CurrentCulture)
            .Aggregate(unicode, static (options, option) => options.Add(option));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes one option, named as the status bar names it.
    /// </summary>
    /// <param name="page">The code page.</param>
    /// <param name="byteOrderMark">Whether a save writes a byte-order mark.</param>
    /// <returns>The option.</returns>
    private static EncodingOption Option(CodePage page, bool byteOrderMark)
    {
        return new EncodingOption
        {
            Name = EncodingName(page, byteOrderMark),
            Encoding = page,
            ByteOrderMark = byteOrderMark,
        };
    }

    #endregion Private Methods
}
