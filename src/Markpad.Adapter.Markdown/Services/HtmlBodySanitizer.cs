namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using AngleSharp;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Ganss.Xss;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Removes everything from rendered HTML that could run script or reach outside the document, against an allow list
/// modeled on the one GitHub applies to Markdown.
/// </summary>
/// <remarks>
/// Whatever is not listed here is removed: <c>script</c>, <c>style</c>, <c>iframe</c>, <c>object</c>, <c>embed</c>,
/// <c>form</c> and <c>svg</c> elements, every <c>on*</c> and <c>style</c> attribute, and every link or image address
/// whose scheme is not <c>http</c>, <c>https</c> or <c>mailto</c>, but for an image's <c>markpad:</c> address.
/// Each address in a <c>srcset</c> is checked on its own, and one that fails is dropped from the list.
/// Relative addresses and <c>#</c> links stay. Table alignment arrives as <c>align</c>, written by
/// <see cref="TableAlignmentConverter"/>.
/// </remarks>
internal sealed class HtmlBodySanitizer
{
    #region Private Fields

    /// <summary>
    /// The scheme Markpad serves a document's images from on Linux, where WebKit will not let it answer https
    /// requests (<see cref="RenderOptions.ImageBaseAddress"/>). It is kept on an image's address only: the image
    /// rewriter has already replaced every image address a document wrote itself in this scheme with a placeholder.
    /// </summary>
    private const string ImageScheme = "markpad:";

    /// <summary>
    /// The elements a document may contain.
    /// </summary>
    private static readonly string[] AllowedTags =
    [
        "a", "abbr", "b", "bdi", "bdo", "blockquote", "br", "caption", "cite", "code", "dd", "del", "details", "dfn",
        "div", "dl", "dt", "em", "figcaption", "figure", "h1", "h2", "h3", "h4", "h5", "h6", "hr", "i", "img", "input",
        "ins", "kbd", "li", "mark", "ol", "p", "picture", "pre", "q", "rp", "rt", "ruby", "s", "samp", "small", "source", "span",
        "strike", "strong", "sub", "summary", "sup", "table", "tbody", "td", "tfoot", "th", "thead", "tr", "tt", "u", "ul",
        "var", "wbr",
    ];

    /// <summary>
    /// The attributes an allowed element may carry, besides <c>data-*</c>.
    /// </summary>
    private static readonly string[] AllowedAttributes =
    [
        "abbr", "align", "alt", "checked", "cite", "class", "colspan", "dir", "disabled", "height", "href", "id",
        "lang", "loading", "media", "open", "reversed", "rowspan", "scope", "sizes", "src", "srcset", "start",
        "title", "type", "value", "width",
    ];

    /// <summary>
    /// The schemes an address may use. An address with no scheme is relative and is kept.
    /// </summary>
    private static readonly string[] AllowedSchemes = ["http", "https", "mailto"];

    /// <summary>
    /// The attributes that hold addresses, checked against <see cref="AllowedSchemes"/>.
    /// </summary>
    private static readonly string[] UriAttributes = ["href", "src", "cite"];

    /// <summary>
    /// The attributes that hold a list of addresses, each checked against <see cref="AllowedSchemes"/> on its own.
    /// </summary>
    private static readonly string[] UriListAttributes = ["srcset"];

    /// <summary>
    /// The configured sanitizer. Sanitizing is thread-safe once its configuration is fixed, as it is here.
    /// </summary>
    private readonly HtmlSanitizer _sanitizer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HtmlBodySanitizer"/> class.
    /// </summary>
    public HtmlBodySanitizer()
    {
        this._sanitizer = new HtmlSanitizer(CreateOptions());
        this._sanitizer.PostProcessDom += OnPostProcessDom;
        this._sanitizer.FilterUrl += OnFilterUrl;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Sanitizes rendered HTML.
    /// </summary>
    /// <param name="html">The HTML Markdig wrote, raw HTML from the document included.</param>
    /// <returns>The HTML with everything not allowed removed.</returns>
    public HtmlFragment Sanitize(string html)
    {
        using (IHtmlDocument document = this.Parse(html))
        {
            this.Clean(document);
            return this.Write(document);
        }
    }

    /// <summary>
    /// Parses rendered HTML into a body the way the sanitizer itself would, so it can be changed before
    /// <see cref="Clean"/> runs. The caller disposes the document.
    /// </summary>
    /// <param name="html">The HTML Markdig wrote, raw HTML from the document included.</param>
    /// <returns>The parsed document.</returns>
    public IHtmlDocument Parse(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        HtmlParser parser = this._sanitizer.HtmlParserFactory();
        return parser.ParseDocument("<!doctype html><html><body>" + html);
    }

    /// <summary>
    /// Removes everything not allowed from a parsed body, in place.
    /// </summary>
    /// <param name="document">A document from <see cref="Parse"/>.</param>
    public void Clean(IHtmlDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        this._sanitizer.SanitizeDom(document, document.Body, string.Empty);
    }

    /// <summary>
    /// Writes a parsed body back out as HTML.
    /// </summary>
    /// <param name="document">A document from <see cref="Parse"/>, cleaned.</param>
    /// <returns>The body's HTML.</returns>
    public HtmlFragment Write(IHtmlDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        IHtmlElement body = document.Body!;
        INodeList nodes = body.ChildNodes;
        return new HtmlFragment(nodes.ToHtml(this._sanitizer.OutputFormatter));
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Builds the allow list. Nothing is taken from HtmlSanitizer's defaults, which allow forms and inline styles.
    /// </summary>
    /// <returns>The options.</returns>
    private static HtmlSanitizerOptions CreateOptions()
    {
        return new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(AllowedTags, StringComparer.OrdinalIgnoreCase),
            AllowedAttributes = new HashSet<string>(AllowedAttributes, StringComparer.OrdinalIgnoreCase),
            AllowedSchemes = new HashSet<string>(AllowedSchemes, StringComparer.OrdinalIgnoreCase),
            UriAttributes = new HashSet<string>(UriAttributes, StringComparer.OrdinalIgnoreCase),
            UriListAttributes = new HashSet<string>(UriListAttributes, StringComparer.OrdinalIgnoreCase),
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedAtRules = new HashSet<CssRuleType>(),
            AllowDataAttributes = true,
        };
    }

    /// <summary>
    /// Keeps <c>input</c> for task-list checkboxes only, and makes every checkbox read-only.
    /// </summary>
    /// <param name="sender">The sanitizer.</param>
    /// <param name="eventArguments">The sanitized document.</param>
    private static void OnPostProcessDom(object? sender, PostProcessDomEventArgs eventArguments)
    {
        IHtmlDocument document = eventArguments.Document;
        IElement[] inputs = document.QuerySelectorAll("input").ToArray();
        foreach (IElement input in inputs.Where(static input => !IsCheckbox(input)))
        {
            input.Remove();
        }

        foreach (IElement checkbox in inputs.Where(IsCheckbox))
        {
            checkbox.SetAttribute("disabled", string.Empty);
        }
    }

    /// <summary>
    /// Keeps an image's <c>markpad:</c> address, which the scheme check would remove, in an <c>img</c>'s
    /// <c>src</c> or <c>srcset</c> and in a <c>picture</c>'s <c>source</c>.
    /// </summary>
    /// <param name="sender">The sanitizer.</param>
    /// <param name="eventArguments">The address and the element that holds it.</param>
    private static void OnFilterUrl(object? sender, FilterUrlEventArgs eventArguments)
    {
        bool isImage = eventArguments.Tag is IHtmlImageElement or IHtmlSourceElement;
        if (isImage && eventArguments.OriginalUrl.StartsWith(ImageScheme, StringComparison.OrdinalIgnoreCase))
        {
            eventArguments.SanitizedUrl = eventArguments.OriginalUrl;
        }
    }

    /// <summary>
    /// Tells whether an <c>input</c> element is a checkbox.
    /// </summary>
    /// <param name="input">The element.</param>
    /// <returns><see langword="true"/> for a checkbox.</returns>
    private static bool IsCheckbox(IElement input)
    {
        return string.Equals(input.GetAttribute("type"), "checkbox", StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
