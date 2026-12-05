namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Linq;
using System.Text.RegularExpressions;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Tells from a rendered document's classes which drawing scripts its export needs, using the same marks the render
/// package's scripts look for (<c>src/web/render</c>).
/// </summary>
internal static class FeatureDetector
{
    #region Private Fields

    /// <summary>
    /// Finds every class attribute. The sanitizer writes attributes in double quotes.
    /// </summary>
    private static readonly Regex ClassAttribute = new Regex(
        @"\sclass=""(?<classes>[^""]*)""",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    #endregion

    #region Public Methods

    /// <summary>
    /// Finds what a rendered document holds.
    /// </summary>
    /// <param name="html">The rendered document's HTML.</param>
    /// <returns>The features found.</returns>
    public static PageFeatures Detect(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        string[] classes = ClassAttribute.Matches(html)
            .SelectMany(static match => match.Groups["classes"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return new PageFeatures
        {
            Math = classes.Contains("math", StringComparer.Ordinal),
            Code = classes.Any(static name => name.StartsWith("language-", StringComparison.Ordinal)),
            Diagrams = classes.Contains("mermaid", StringComparer.Ordinal),
        };
    }

    #endregion
}
