namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Renders an export's local images under an address no real page uses, then replaces each with where the export
/// put the image.
/// </summary>
internal static class ImageLinks
{
    #region Fields

    /// <summary>
    /// The image host the export renders with. The <c>.invalid</c> top-level domain never resolves, and the renderer
    /// blocks any image the document itself points at this host. Declared first: the pattern below is built from it.
    /// </summary>
    public static readonly Uri Base = new Uri("https://images.markpad.invalid/");

    /// <summary>
    /// Finds an image address under <see cref="Base"/>: the token, a slash and the file's escaped name. The name stops
    /// at a comma too, which escaping never leaves in it, so the comma after an address in a <c>srcset</c> stays.
    /// </summary>
    private static readonly Regex ImageAddress = new Regex(
        Regex.Escape(Base.AbsoluteUri) + @"(?<token>[0-9a-f]{32})/[^""'\s>,]*",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    #endregion

    #region Public Methods

    /// <summary>
    /// Replaces each image address with the address the export gives it.
    /// </summary>
    /// <param name="html">The rendered document's HTML.</param>
    /// <param name="addresses">The address of each image, by token, already encoded for an attribute.</param>
    /// <returns>The HTML with its images' addresses replaced.</returns>
    public static string Rewrite(string html, IReadOnlyDictionary<ImageToken, string> addresses)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(addresses);
        return ImageAddress.Replace(
            html,
            match => addresses.GetValueOrDefault(new ImageToken(match.Groups["token"].Value), match.Value));
    }

    #endregion
}
