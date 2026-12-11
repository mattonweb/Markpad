namespace Markpad.Adapter.Markdown.Services;

using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.EmphasisExtras;

/// <summary>
/// Builds the one Markdig pipeline Markpad parses with. The extensions are picked one by one to match GitHub, rather
/// than taken from Markdig's advanced set, which adds syntax GitHub does not have: generic attributes, figures,
/// citations, custom containers, definition lists and media embeds. Obsidian's syntax comes from Markpad's own
/// extension, whose callouts take the place of Markdig's alert blocks.
/// </summary>
internal static class MarkdownPipelineFactory
{
    #region Public Methods

    /// <summary>
    /// Builds the pipeline. A Markdig pipeline is thread-safe once built, so one instance serves every render.
    /// </summary>
    /// <param name="obsidian">Adds Obsidian's syntax.</param>
    /// <returns>The pipeline.</returns>
    public static MarkdownPipeline Create(ObsidianExtension obsidian)
    {
        MarkdownPipelineBuilder builder = new MarkdownPipelineBuilder();

        // Every syntax node records its exact span, which the outline, scroll sync and Live Preview rely on.
        builder.UsePreciseSourceLocation();

        // Front matter: YAML between --- lines, and TOML between +++ lines as Hugo writes it.
        builder.UseYamlFrontMatter();
        builder.Extensions.Add(new TomlFrontMatterExtension());

        // GitHub Flavored Markdown.
        builder.UsePipeTables();
        builder.UseTaskLists();
        builder.UseAutoLinks();
        builder.UseFootnotes();
        builder.UseAutoIdentifiers(AutoIdentifierOptions.GitHub);
        builder.UseEmojiAndSmiley(enableSmileys: false);

        // ~~strikethrough~~ as on GitHub, and ==highlight== as in Obsidian.
        builder.UseEmphasisExtras(EmphasisExtraOptions.Strikethrough | EmphasisExtraOptions.Marked);

        // Math and Mermaid are left as marked-up source here; the page's render script draws them.
        builder.UseMathematics();
        builder.UseDiagrams();

        // Wikilinks, embeds, callouts (GitHub's alerts among them), comments, tags and block identifiers.
        builder.Extensions.Add(obsidian);

        return builder.Build();
    }

    #endregion
}
