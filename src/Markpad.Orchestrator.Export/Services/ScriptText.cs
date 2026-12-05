namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// Makes a script safe to put inside a <c>script</c> element.
/// </summary>
internal static class ScriptText
{
    #region Private Fields

    /// <summary>
    /// Finds the <c>&lt;</c> that starts <c>&lt;/script</c>, <c>&lt;script</c> or <c>&lt;!--</c>, in any case.
    /// </summary>
    private static readonly Regex ParserSequence = new Regex(
        "<(?=/?script|!--)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes the <c>&lt;</c> of every <c>&lt;/script</c>, <c>&lt;script</c> and <c>&lt;!--</c> as <c>\x3C</c>. An
    /// HTML parser would end the element at the first, and the other two change how it looks for the end. In the
    /// bundles these appear only inside strings and regular expressions, where <c>\x3C</c> means the same character.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <returns>The script, safe to embed.</returns>
    public static string Escape(string script)
    {
        ArgumentNullException.ThrowIfNull(script);
        return ParserSequence.Replace(script, @"\x3C");
    }

    #endregion
}
