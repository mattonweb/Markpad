namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Export.Contracts;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Exports a document to HTML with the same renderer as the screen (PRD EXP-1 to EXP-3). Local images are rendered
/// under <see cref="ImageLinks.Base"/>, read through the image reader, and embedded or copied; images on the web
/// stay as links. Only the scripts and fonts the document needs go into the export.
/// </summary>
internal sealed class HtmlExporter : IHtmlExporter
{
    #region Private Fields

    /// <summary>
    /// The export's encoding: UTF-8 with no byte order mark, as the page declares.
    /// </summary>
    private static readonly UTF8Encoding PageEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Renders the document and reads its images.
    /// </summary>
    private readonly MarkdownReaders _markdown;

    /// <summary>
    /// Reads the export's style sheet, scripts and fonts.
    /// </summary>
    private readonly ExportAssets _assets;

    /// <summary>
    /// Writes the export's files.
    /// </summary>
    private readonly IFileWriter _writer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HtmlExporter"/> class.
    /// </summary>
    /// <param name="renderer">Renders the document.</param>
    /// <param name="images">Reads the document's local images.</param>
    /// <param name="assets">Reads the export's style sheet, scripts and fonts.</param>
    /// <param name="writer">Writes the export's files.</param>
    public HtmlExporter(IMarkdownRenderer renderer, IImageReader images, ExportAssets assets, IFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(writer);
        this._markdown = new MarkdownReaders { Renderer = renderer, Images = images };
        this._assets = assets;
        this._writer = writer;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<ExportOutcome> ExportAsync(ExportRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsSource(request))
        {
            return new ExportOutcome { Status = ExportStatus.SameAsSource, ImagesIncluded = 0, ImagesMissing = 0 };
        }

        RenderedDocument rendered = this.Render(request);
        IExportForm form = request.Form == ExportForm.SingleFile
            ? new SingleFileForm()
            : new FolderForm(request.Target);
        ImagePlacement[] images = await this.PlaceImagesAsync(rendered.Images, form, cancellationToken)
            .ConfigureAwait(false);
        string html = this.Compose(request, rendered, images, form);
        bool written = await this.WriteAsync(form.Files, request.Target, html, cancellationToken)
            .ConfigureAwait(false);
        return new ExportOutcome
        {
            Status = written ? ExportStatus.Exported : ExportStatus.Refused,
            ImagesIncluded = images.Count(static image => image.Included),
            ImagesMissing = images.Count(static image => !image.Included)
                + rendered.Images.Count(static image => image.Status == ImageStatus.Missing),
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether the target is the document's own file.
    /// </summary>
    /// <param name="request">The export request.</param>
    /// <returns><see langword="true"/> when the export would overwrite the document.</returns>
    private static bool IsSource(ExportRequest request)
    {
        return request.Source is DocumentPath source && string.Equals(
            Path.GetFullPath(source.Value),
            Path.GetFullPath(request.Target.Value),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the page's title: the document's first top-level heading, or else its file's name.
    /// </summary>
    /// <param name="request">The export request.</param>
    /// <param name="rendered">The rendered document.</param>
    /// <returns>The title.</returns>
    private static string TitleOf(ExportRequest request, RenderedDocument rendered)
    {
        OutlineHeading? heading = rendered.Outline.FirstOrDefault(static heading => heading.Level.Value == 1);
        DocumentPath named = request.Source ?? request.Target;
        return heading?.Text.Value ?? Path.GetFileNameWithoutExtension(named.Value);
    }

    /// <summary>
    /// Reads a stream whole and closes it.
    /// </summary>
    /// <param name="content">The stream.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The stream's bytes.</returns>
    private static async Task<byte[]> ReadAllAsync(Stream content, CancellationToken cancellationToken)
    {
        using (content)
        using (MemoryStream copy = new MemoryStream())
        {
            await content.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
            return copy.ToArray();
        }
    }

    /// <summary>
    /// Renders the document, with its local images under the export's image host.
    /// </summary>
    /// <param name="request">The export request.</param>
    /// <returns>The rendered document.</returns>
    private RenderedDocument Render(ExportRequest request)
    {
        DocumentLocation? location = request.Source is DocumentPath source
            ? new DocumentLocation(source.Value)
            : null;
        RenderOptions options = new RenderOptions
        {
            AllowRemoteImages = request.AllowRemoteImages,
            ImageBaseAddress = ImageLinks.Base,
        };
        return this._markdown.Renderer.Render(new MarkdownSource(request.Text.Value), location, options);
    }

    /// <summary>
    /// Places each local image the document shows, once however many times it is shown.
    /// </summary>
    /// <param name="images">The rendered document's images.</param>
    /// <param name="form">The export's form.</param>
    /// <param name="cancellationToken">A token that cancels the reads.</param>
    /// <returns>Where each image ended up.</returns>
    private async Task<ImagePlacement[]> PlaceImagesAsync(
        ImageResource[] images,
        IExportForm form,
        CancellationToken cancellationToken)
    {
        List<ImagePlacement> placements = new List<ImagePlacement>();
        IEnumerable<ImageResource> found = images
            .Where(static image => image.Token is not null)
            .DistinctBy(static image => image.Token);
        foreach (ImageResource image in found)
        {
            placements.Add(await this.PlaceImageAsync(image, form, cancellationToken).ConfigureAwait(false));
        }

        return placements.ToArray();
    }

    /// <summary>
    /// Places one local image. An image that cannot be read now, such as one deleted since the render, keeps the
    /// document's own link.
    /// </summary>
    /// <param name="image">The image, which has a token.</param>
    /// <param name="form">The export's form.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>Where the image ended up.</returns>
    private async Task<ImagePlacement> PlaceImageAsync(
        ImageResource image,
        IExportForm form,
        CancellationToken cancellationToken)
    {
        ImageToken token = image.Token ?? throw new ArgumentException("The image has no token.", nameof(image));
        ImageContent? content = await this._markdown.Images.OpenAsync(token, cancellationToken).ConfigureAwait(false);
        if (content is null)
        {
            string link = WebUtility.HtmlEncode(image.Reference.Value);
            return new ImagePlacement { Token = token, Address = link, Included = false };
        }

        byte[] bytes = await ReadAllAsync(content.Content, cancellationToken).ConfigureAwait(false);
        string fileName = Path.GetFileName(image.Path?.Value ?? token.Value);
        string address = form.PlaceImage(fileName, content.ContentType, bytes);
        return new ImagePlacement { Token = token, Address = address, Included = true };
    }

    /// <summary>
    /// Writes the page: the style sheet with only the fonts the document needs, the body with its images' new
    /// addresses, and only the scripts it needs.
    /// </summary>
    /// <param name="request">The export request.</param>
    /// <param name="rendered">The rendered document.</param>
    /// <param name="images">Where each image ended up.</param>
    /// <param name="form">The export's form.</param>
    /// <returns>The page's HTML.</returns>
    private string Compose(
        ExportRequest request,
        RenderedDocument rendered,
        ImagePlacement[] images,
        IExportForm form)
    {
        Dictionary<ImageToken, string> addresses = images.ToDictionary(
            static image => image.Token,
            static image => image.Address);
        string body = ImageLinks.Rewrite(rendered.Body.Value, addresses);
        PageFeatures features = FeatureDetector.Detect(body);
        string styleSheet = this._assets.ReadStyleSheet();
        string style = features.Math
            ? StyleSheetFonts.KeepWoff2(styleSheet, font => form.PlaceFont(font, this._assets.ReadFont(font)))
            : StyleSheetFonts.RemoveFonts(styleSheet);
        PageParts parts = new PageParts
        {
            Title = TitleOf(request, rendered),
            Style = style,
            Body = body,
            Scripts = this.ScriptsFor(features, form),
        };
        return PageComposer.Compose(parts);
    }

    /// <summary>
    /// Places the scripts a document needs: the text script for math and code, the diagram script for diagrams.
    /// </summary>
    /// <param name="features">What the document holds.</param>
    /// <param name="form">The export's form.</param>
    /// <returns>The <c>script</c> elements, one per line.</returns>
    private string ScriptsFor(PageFeatures features, IExportForm form)
    {
        StringBuilder scripts = new StringBuilder();
        if (features.NeedsTextScript)
        {
            scripts.Append(form.PlaceScript("export-text.js", this._assets.ReadScript("export-text.js"))).Append('\n');
        }

        if (features.Diagrams)
        {
            string diagrams = this._assets.ReadScript("export-diagrams.js");
            scripts.Append(form.PlaceScript("export-diagrams.js", diagrams)).Append('\n');
        }

        return scripts.ToString();
    }

    /// <summary>
    /// Writes the folder's files, then the HTML file, stopping at the first refusal so the HTML file never points
    /// at a file that was not written.
    /// </summary>
    /// <param name="files">The files beside the HTML file.</param>
    /// <param name="target">The HTML file.</param>
    /// <param name="html">The page's HTML.</param>
    /// <param name="cancellationToken">A token that cancels the writes.</param>
    /// <returns><see langword="true"/> when every file was written.</returns>
    private async Task<bool> WriteAsync(
        IReadOnlyCollection<ExportFile> files,
        DocumentPath target,
        string html,
        CancellationToken cancellationToken)
    {
        ExportFile page = new ExportFile { Path = target, Bytes = PageEncoding.GetBytes(html) };
        bool written = true;
        foreach (ExportFile file in files.Append(page).TakeWhile(_ => written))
        {
            written = await this._writer.WriteAsync(file.Path, file.Bytes, cancellationToken).ConfigureAwait(false);
        }

        return written;
    }

    #endregion
}
