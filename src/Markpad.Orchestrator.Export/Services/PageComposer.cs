namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Net;
using System.Text;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Writes an exported page: the rendered document inside the same container as the rendered view, with the view's
/// look, following the reader's light or dark setting.
/// </summary>
internal static class PageComposer
{
    #region Private Fields

    /// <summary>
    /// The rendered view's page layout (<c>src/web/document/src/document.css</c>): GitHub's reading width, with the
    /// view's background filling the window.
    /// </summary>
    private const string Layout =
        "html,body{margin:0}"
        + ".markdown-body{box-sizing:border-box;min-height:100vh;padding:32px max(32px,calc((100% - 980px) / 2))}";

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes the page.
    /// </summary>
    /// <param name="parts">The page's pieces.</param>
    /// <returns>The whole HTML document, with <c>\n</c> line endings.</returns>
    public static string Compose(PageParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        StringBuilder page = new StringBuilder();
        page.Append("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\">\n")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n")
            .Append("<meta name=\"color-scheme\" content=\"light dark\">\n")
            .Append("<meta name=\"generator\" content=\"Markpad\">\n")
            .Append("<title>").Append(WebUtility.HtmlEncode(parts.Title)).Append("</title>\n")
            .Append("<style>").Append(Layout).Append("</style>\n")
            .Append("<style>").Append(EscapeStyle(parts.Style)).Append("</style>\n")
            .Append("</head>\n<body>\n<main class=\"markdown-body\">\n")
            .Append(parts.Body)
            .Append("\n</main>\n");
        page.Append(parts.Scripts).Append("</body>\n</html>\n");
        return page.ToString();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes the slash of every <c>&lt;/style</c> as a CSS escape, so the style sheet cannot end its element early.
    /// </summary>
    /// <param name="style">The style sheet.</param>
    /// <returns>The style sheet, safe to embed.</returns>
    private static string EscapeStyle(string style)
    {
        return style.Replace("</style", "<\\/style", StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
