namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// Adjusts the font rules of the export's style sheet, which the render package builds with each KaTeX font in three
/// formats (<c>src/web/render/vite.export.config.ts</c>).
/// </summary>
internal static class StyleSheetFonts
{
    #region Private Fields

    /// <summary>
    /// Finds a whole <c>@font-face</c> rule in the minified style sheet.
    /// </summary>
    private static readonly Regex FontRule = new Regex(
        @"@font-face\{[^}]*\}",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    /// <summary>
    /// Finds a font rule's sources, capturing the file name of its WOFF2 source.
    /// </summary>
    private static readonly Regex FontSources = new Regex(
        @"src:url\(""?(?:[^)""]*/)?(?<file>[^/)""]+\.woff2)""?\)\s*format\(""woff2""\)[^;}]*",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    #endregion

    #region Public Methods

    /// <summary>
    /// Removes every font rule, for an export with no math, which needs none of KaTeX's fonts.
    /// </summary>
    /// <param name="styleSheet">The style sheet.</param>
    /// <returns>The style sheet without font rules.</returns>
    public static string RemoveFonts(string styleSheet)
    {
        ArgumentNullException.ThrowIfNull(styleSheet);
        return FontRule.Replace(styleSheet, string.Empty);
    }

    /// <summary>
    /// Keeps only each font's WOFF2 source, which every browser that runs the export's scripts reads, at the address
    /// the export gives it.
    /// </summary>
    /// <param name="styleSheet">The style sheet.</param>
    /// <param name="place">Places a font by its file name and returns the address to use.</param>
    /// <returns>The style sheet with one source per font.</returns>
    public static string KeepWoff2(string styleSheet, Func<string, string> place)
    {
        ArgumentNullException.ThrowIfNull(styleSheet);
        ArgumentNullException.ThrowIfNull(place);
        return FontSources.Replace(
            styleSheet,
            match => "src:url(" + place(match.Groups["file"].Value) + ")format(\"woff2\")");
    }

    #endregion
}
