namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Net;
using Markdig;
using Markdig.Extensions.Yaml;
using Markdig.Helpers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.HtmlRenderers;

/// <summary>
/// Renders the note an embed names, written <c>![[Note]]</c>, <c>![[Note#Heading]]</c> or <c>![[Note#^block]]</c>
/// (PRD OBS-7). The note is rendered with the same pipeline, so it may embed others, at most three levels deep; an
/// embed that would show a note already being embedded on the way stops with a visible marker, as does one past the
/// depth limit. The links and images in an embedded note are rewritten to read from the shown document's folder.
/// </summary>
internal sealed class NoteEmbeds
{
    #region Private Fields

    /// <summary>
    /// How deeply embeds nest.
    /// </summary>
    private const int MostDepth = 3;

    /// <summary>
    /// The largest note embedded: 1 MB.
    /// </summary>
    private const long MostBytes = 1024 * 1024;

    /// <summary>
    /// Finds the note an embed names.
    /// </summary>
    private readonly WikiLinkResolver _resolver;

    /// <summary>
    /// Reads the note.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="NoteEmbeds"/> class.
    /// </summary>
    /// <param name="resolver">Finds the note an embed names.</param>
    /// <param name="fileSystem">Reads the note.</param>
    public NoteEmbeds(WikiLinkResolver resolver, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._resolver = resolver;
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Renders an embed's content: a link to the note, then its text, or the marker that says why it stopped. A
    /// file that is not Markdown shows as a link.
    /// </summary>
    /// <param name="target">What the embed names.</param>
    /// <param name="scope">Where the embed is.</param>
    /// <param name="pipeline">The pipeline to parse the note with.</param>
    /// <returns>The HTML, not yet sanitized.</returns>
    public string Render(WikiTarget target, LinkScope scope, MarkdownPipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(pipeline);
        WikiResolution resolution = this._resolver.Resolve(target, scope);
        string link = "<p class=\"markdown-embed-title\">" + LinkHtml(resolution, target) + "</p>\n";
        if (resolution.Path is not { } note)
        {
            return Stopped("Note not found: " + target.Written);
        }

        if (!IsMarkdown(note))
        {
            return link;
        }

        if (IsEmbedding(note, scope))
        {
            return Stopped(target.Written + " is not embedded here: it would embed itself.");
        }

        if (scope.Embedders.Length >= MostDepth)
        {
            return Stopped(target.Written + " is not embedded: embeds stop at three levels.");
        }

        return link + this.RenderNote(note, target, scope, pipeline);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes the marker for an embed that stopped.
    /// </summary>
    /// <param name="message">Why it stopped.</param>
    /// <returns>The HTML.</returns>
    private static string Stopped(string message)
    {
        return "<p class=\"markdown-embed-stopped\">" + WebUtility.HtmlEncode(message) + "</p>\n";
    }

    /// <summary>
    /// Writes a link to the embedded file.
    /// </summary>
    /// <param name="resolution">What the embed resolved to.</param>
    /// <param name="target">What the embed names.</param>
    /// <returns>The HTML.</returns>
    private static string LinkHtml(WikiResolution resolution, WikiTarget target)
    {
        return "<a class=\"wikilink\" href=\"" + WebUtility.HtmlEncode(resolution.Href) + "\">" +
            WebUtility.HtmlEncode(target.Label ?? target.Written) + "</a>";
    }

    /// <summary>
    /// Tells whether a file is Markdown.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns><see langword="true"/> for a <c>.md</c> or <c>.markdown</c> file.</returns>
    private static bool IsMarkdown(FilePath file)
    {
        string extension = Path.GetExtension(file.Value);
        return extension.Equals(".md", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".markdown", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tells whether a note is already being shown on the way to this embed.
    /// </summary>
    /// <param name="note">The note.</param>
    /// <param name="scope">Where the embed is.</param>
    /// <returns>Whether embedding it would be a cycle.</returns>
    private static bool IsEmbedding(FilePath note, LinkScope scope)
    {
        bool here = scope.Location is { } location &&
            string.Equals(location.Value, note.Value, StringComparison.OrdinalIgnoreCase);
        return here || scope.Embedders.Any(embedder =>
            string.Equals(embedder.Value, note.Value, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Picks the blocks an embed shows: the note without its front matter, a heading and what follows it up to the
    /// next heading as high, or the block with an identifier.
    /// </summary>
    /// <param name="document">The note, parsed.</param>
    /// <param name="fragment">The heading or block after <c>#</c>, or <see langword="null"/>.</param>
    /// <returns>The blocks, or <see langword="null"/> when the heading or block is not there.</returns>
    private static Block[]? Section(MarkdownDocument document, string? fragment)
    {
        string last = fragment?.Split('#').LastOrDefault(static part => part.Trim().Length > 0)?.Trim() ?? string.Empty;
        if (last.Length == 0)
        {
            return document.Where(static block => block is not YamlFrontMatterBlock).ToArray();
        }

        if (last.StartsWith('^'))
        {
            Block? block = document.Descendants<Block>().FirstOrDefault(found => found.TryGetAttributes()?.Id == last);
            return block switch
            {
                null => null,
                ListItemBlock item => item.ToArray(),
                _ => [block],
            };
        }

        string anchor = LinkHelper.UrilizeAsGfm(last);
        HeadingBlock? heading = document.OfType<HeadingBlock>()
            .FirstOrDefault(found => LinkHelper.UrilizeAsGfm(InlineTextReader.Read(found.Inline)) == anchor);
        if (heading is null)
        {
            return null;
        }

        return document
            .SkipWhile(block => !ReferenceEquals(block, heading))
            .TakeWhile(block => ReferenceEquals(block, heading) || !Ends(block, heading))
            .ToArray();
    }

    /// <summary>
    /// Tells whether a block ends a heading's section: a heading as high as it, or higher.
    /// </summary>
    /// <param name="block">The block after the heading.</param>
    /// <param name="heading">The heading.</param>
    /// <returns>Whether it does.</returns>
    private static bool Ends(Block block, HeadingBlock heading)
    {
        return block is HeadingBlock next && next.Level <= heading.Level;
    }

    /// <summary>
    /// Rewrites a link or image address in an embedded note to read from the shown document's folder.
    /// </summary>
    /// <param name="link">The link or image.</param>
    /// <param name="note">The embedded note.</param>
    /// <param name="page">The shown document.</param>
    private static void Rebase(LinkInline link, DocumentLocation note, DocumentLocation page)
    {
        string? url = link.Url;
        if (url is null || url.StartsWith('#'))
        {
            return;
        }

        ResolvedAddress address = AddressResolver.Resolve(url, note);
        if (address.Kind != AddressKind.Local || address.Path is not { } file)
        {
            return;
        }

        int suffix = url.IndexOfAny(['?', '#']);
        link.Url = Hrefs.Relative(file, Hrefs.FolderOf(page)) + (suffix < 0 ? string.Empty : url.Substring(suffix));
    }

    /// <summary>
    /// Writes blocks with a renderer of their own, whose links resolve from the embedded note.
    /// </summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="scope">The embedded note's scope.</param>
    /// <param name="pipeline">The pipeline.</param>
    /// <returns>The HTML.</returns>
    private static string Write(Block[] blocks, LinkScope scope, MarkdownPipeline pipeline)
    {
        using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
        {
            ObsidianHtmlRenderer renderer = new ObsidianHtmlRenderer(writer, scope);
            pipeline.Setup(renderer);
            foreach (Block block in blocks)
            {
                renderer.Render(block);
            }

            writer.Flush();
            return writer.ToString();
        }
    }

    /// <summary>
    /// Reads, parses and renders the part of a note an embed shows.
    /// </summary>
    /// <param name="note">The note.</param>
    /// <param name="target">What the embed names.</param>
    /// <param name="scope">Where the embed is.</param>
    /// <param name="pipeline">The pipeline to parse the note with.</param>
    /// <returns>The HTML, or the marker that says why it could not be shown.</returns>
    private string RenderNote(FilePath note, WikiTarget target, LinkScope scope, MarkdownPipeline pipeline)
    {
        string? text = this.Read(note);
        if (text is null)
        {
            return Stopped(target.Written + " could not be embedded: it is too large or could not be read.");
        }

        try
        {
            Block[]? blocks = Section(Markdown.Parse(text, pipeline), target.Fragment);
            if (blocks is null)
            {
                return Stopped("Not found in " + target.Path + ": " + target.Fragment);
            }

            DocumentLocation location = new DocumentLocation(note.Value);
            DocumentLocation page = scope.Page ?? scope.Location ?? location;
            FilePath[] embedders = scope.Location is { } outer
                ? [.. scope.Embedders, new FilePath(outer.Value)]
                : scope.Embedders;
            foreach (LinkInline link in blocks.SelectMany(static block => block.Descendants<LinkInline>()))
            {
                Rebase(link, location, page);
            }

            return Write(blocks, new LinkScope { Location = location, Page = page, Embedders = embedders }, pipeline);
        }
        catch (ArgumentException)
        {
            // Markdig's nesting limit, while parsing or writing.
            return Stopped(target.Written + " could not be embedded: it nests too deeply.");
        }
    }

    /// <summary>
    /// Reads a note's text, with its line endings made <c>\n</c> as the session's are.
    /// </summary>
    /// <param name="note">The note.</param>
    /// <returns>The text, or <see langword="null"/> when it is too large or cannot be read.</returns>
    private string? Read(FilePath note)
    {
        try
        {
            IFileInfo file = this._fileSystem.FileInfo.New(note.Value);
            return file.Length > MostBytes
                ? null
                : this._fileSystem.File.ReadAllText(note.Value).ReplaceLineEndings("\n");
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    #endregion
}
