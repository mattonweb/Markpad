namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Opens the render package's files from this assembly's embedded resources, where the build puts them under
/// <c>Markpad/Render/</c> (<c>src/web/WebBuild.targets</c>).
/// </summary>
internal sealed class RenderAssetReader : IRenderAssetReader
{
    /// <summary>
    /// The manifest name prefix the build gives the package's files.
    /// </summary>
    private const string ResourcePrefix = "Markpad/Render/";

    /// <summary>
    /// The content type for each kind of file the package holds. A file of any other kind is never served.
    /// </summary>
    private static readonly FrozenDictionary<string, MediaType> MediaTypes = new Dictionary<string, MediaType>
    {
        [".js"] = new MediaType("text/javascript; charset=utf-8"),
        [".css"] = new MediaType("text/css; charset=utf-8"),
        [".woff2"] = new MediaType("font/woff2"),
        [".woff"] = new MediaType("font/woff"),
        [".ttf"] = new MediaType("font/ttf"),
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The assembly the files are embedded in.
    /// </summary>
    private readonly Assembly _assembly = typeof(RenderAssetReader).Assembly;

    /// <inheritdoc/>
    public RenderAsset? Open(AssetPath path)
    {
        if (!MediaTypes.TryGetValue(Path.GetExtension(path.Value), out MediaType contentType))
        {
            return null;
        }

        Stream? content = this._assembly.GetManifestResourceStream(ResourcePrefix + path.Value);
        return content is null ? null : new RenderAsset { ContentType = contentType, Content = content };
    }
}
