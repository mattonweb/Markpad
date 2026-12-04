namespace Markpad.Adapter.Markdown.Services;

using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Helpers;
using Markdig.Renderers;

/// <summary>
/// Builds the one Markdig pipeline Markpad parses with. The extensions are picked one by one to match GitHub, rather
/// than taken from Markdig's advanced set, which adds syntax GitHub does not have: generic attributes, figures,
/// citations, custom containers, definition lists and media embeds.
/// </summary>
internal static class MarkdownPipelineFactory
{
    #region Public Methods

    /// <summary>
    /// Builds the pipeline. A Markdig pipeline is thread-safe once built, so one instance serves every render.
    /// </summary>
    /// <returns>The pipeline.</returns>
    public static MarkdownPipeline Create()
    {
        MarkdownPipelineBuilder builder = new MarkdownPipelineBuilder();

        // Every syntax node records its exact span, which the outline, scroll sync and Live Preview rely on.
        builder.UsePreciseSourceLocation();
        builder.UseYamlFrontMatter();

        // GitHub Flavored Markdown.
        builder.UsePipeTables();
        builder.UseTaskLists();
        builder.UseAutoLinks();
        builder.UseFootnotes();
        builder.UseAutoIdentifiers(AutoIdentifierOptions.GitHub);
        builder.UseEmojiAndSmiley(enableSmileys: false);
        builder.UseAlertBlocks(WriteAlertTitle);

        // ~~strikethrough~~ as on GitHub, and ==highlight== as in Obsidian.
        builder.UseEmphasisExtras(EmphasisExtraOptions.Strikethrough | EmphasisExtraOptions.Marked);

        // Math and Mermaid are left as marked-up source here; the page's render script draws them.
        builder.UseMathematics();
        builder.UseDiagrams();

        return builder.Build();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes an alert's title. Markdig's default also writes GitHub's icon as inline SVG; the sanitizer allows no
    /// SVG, so the stylesheet draws the icon instead.
    /// </summary>
    /// <param name="renderer">The renderer writing the alert.</param>
    /// <param name="kind">The alert's kind as written, such as <c>NOTE</c>.</param>
    private static void WriteAlertTitle(HtmlRenderer renderer, StringSlice kind)
    {
        renderer.Write("<p class=\"markdown-alert-title\">");
        renderer.WriteEscape(TitleOf(kind.ToString()));
        renderer.WriteLine("</p>");
    }

    /// <summary>
    /// Gives the title GitHub shows for an alert kind.
    /// </summary>
    /// <param name="kind">The alert's kind as written.</param>
    /// <returns>The title.</returns>
    private static string TitleOf(string kind)
    {
        return kind.ToUpperInvariant() switch
        {
            "NOTE" =>
                "Note",
            "TIP" =>
                "Tip",
            "IMPORTANT" =>
                "Important",
            "WARNING" =>
                "Warning",
            "CAUTION" =>
                "Caution",
            _ =>
                kind,
        };
    }

    #endregion
}
