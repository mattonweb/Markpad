namespace Markpad.Adapter.Markdown.Services;

using System;
using AngleSharp.Html.Dom;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Turns the HTML Markdig wrote into the body the page shows, in one parse: images get addresses the page can load,
/// everything not allowed is removed, and the links that remain are read.
/// </summary>
internal sealed class HtmlBodyComposer
{
    #region Private Fields

    /// <summary>
    /// Parses, cleans and writes the HTML.
    /// </summary>
    private readonly HtmlBodySanitizer _sanitizer;

    /// <summary>
    /// Gives each image an address the page can load.
    /// </summary>
    private readonly ImageAddressRewriter _imageRewriter;

    /// <summary>
    /// Reads and resolves the links.
    /// </summary>
    private readonly LinkReader _linkReader;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HtmlBodyComposer"/> class.
    /// </summary>
    /// <param name="sanitizer">Parses, cleans and writes the HTML.</param>
    /// <param name="imageRewriter">Gives each image an address the page can load.</param>
    /// <param name="linkReader">Reads and resolves the links.</param>
    public HtmlBodyComposer(HtmlBodySanitizer sanitizer, ImageAddressRewriter imageRewriter, LinkReader linkReader)
    {
        ArgumentNullException.ThrowIfNull(sanitizer);
        ArgumentNullException.ThrowIfNull(imageRewriter);
        ArgumentNullException.ThrowIfNull(linkReader);
        this._sanitizer = sanitizer;
        this._imageRewriter = imageRewriter;
        this._linkReader = linkReader;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Composes one render's body.
    /// </summary>
    /// <param name="html">The HTML Markdig wrote, raw HTML from the document included.</param>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <param name="options">The render's options.</param>
    /// <param name="tasks">
    /// The secret <see cref="TaskBoxes"/> marked the document's tasks with, or <see langword="null"/> to leave every
    /// checkbox read-only.
    /// </param>
    /// <returns>The sanitized body, with its images and links.</returns>
    public RenderedBody Compose(
        string html,
        DocumentLocation? location,
        RenderOptions options,
        TaskMark? tasks = null)
    {
        using (IHtmlDocument document = this._sanitizer.Parse(html))
        {
            // Images first: a drive path is rewritten before the sanitizer would drop it as an unknown scheme.
            ImageResource[] images = this._imageRewriter.Rewrite(document, location, options);
            this._sanitizer.Clean(document);
            if (tasks is { } mark)
            {
                TaskBoxes.Enable(document, mark);
            }

            return new RenderedBody
            {
                Html = this._sanitizer.Write(document),
                Images = images,
                Links = this._linkReader.Read(document, location),
            };
        }
    }

    #endregion
}
