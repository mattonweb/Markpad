namespace Markpad.Application.Desktop.Pages;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Opens the document page's files from this assembly's embedded resources, where the build puts them under
/// <c>Markpad/Document/</c> (<c>src/web/WebBuild.targets</c>).
/// </summary>
internal sealed class DocumentAssetReader
{
    /// <summary>
    /// The page's file name.
    /// </summary>
    public const string PageName = "document.html";

    /// <summary>
    /// The manifest name prefix the build gives the page's files.
    /// </summary>
    private const string ResourcePrefix = "Markpad/Document/";

    /// <summary>
    /// The content type for each kind of file the page holds. A file of any other kind is never served.
    /// </summary>
    private static readonly FrozenDictionary<string, MediaType> MediaTypes = new Dictionary<string, MediaType>
    {
        [".html"] = new MediaType("text/html; charset=utf-8"),
        [".js"] = new MediaType("text/javascript; charset=utf-8"),
        [".css"] = new MediaType("text/css; charset=utf-8"),
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The assembly the files are embedded in.
    /// </summary>
    private readonly Assembly _assembly = typeof(DocumentAssetReader).Assembly;

    #region Public Methods

    /// <summary>
    /// Opens one of the page's files.
    /// </summary>
    /// <param name="path">The file's path, such as <c>document.html</c> or <c>assets/document.js</c>.</param>
    /// <returns>The file, or <see langword="null"/> when the page has no such file.</returns>
    public PageResponse? Open(AssetPath path)
    {
        if (!MediaTypes.TryGetValue(Path.GetExtension(path.Value), out MediaType contentType))
        {
            return null;
        }

        Stream? content = this._assembly.GetManifestResourceStream(ResourcePrefix + path.Value);
        PageResponseKind kind = path.Value == PageName ? PageResponseKind.Page : PageResponseKind.Asset;
        return content is null ? null : new PageResponse { ContentType = contentType, Content = content, Kind = kind };
    }

    #endregion Public Methods
}
