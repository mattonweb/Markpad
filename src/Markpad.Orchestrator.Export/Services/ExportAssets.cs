namespace Markpad.Orchestrator.Export.Services;

using System;
using System.IO;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Reads the style sheet, scripts and fonts the render package builds for exports (docs/SDD.md section 2.1).
/// </summary>
internal sealed class ExportAssets
{
    #region Private Fields

    /// <summary>
    /// Reads the render package's embedded files.
    /// </summary>
    private readonly IRenderAssetReader _reader;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportAssets"/> class.
    /// </summary>
    /// <param name="reader">Reads the render package's embedded files.</param>
    public ExportAssets(IRenderAssetReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this._reader = reader;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Reads the style sheet: GitHub's Markdown styles, KaTeX's and highlight.js's, and the rendered view's own.
    /// </summary>
    /// <returns>The style sheet.</returns>
    public string ReadStyleSheet()
    {
        return Encoding.UTF8.GetString(this.Read("export/export.css"));
    }

    /// <summary>
    /// Reads one of the export scripts.
    /// </summary>
    /// <param name="fileName">The script's file name: <c>export-text.js</c> or <c>export-diagrams.js</c>.</param>
    /// <returns>The script's text.</returns>
    public string ReadScript(string fileName)
    {
        return Encoding.UTF8.GetString(this.Read("export/" + fileName));
    }

    /// <summary>
    /// Reads one of KaTeX's fonts.
    /// </summary>
    /// <param name="fileName">The font's file name, as the style sheet names it.</param>
    /// <returns>The font's bytes.</returns>
    public byte[] ReadFont(string fileName)
    {
        return this.Read("fonts/" + fileName);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Reads an embedded file whole. A missing file means the render package was not built with its export bundles.
    /// </summary>
    /// <param name="path">The file's path under the render package.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="InvalidOperationException">The file is not embedded.</exception>
    private byte[] Read(string path)
    {
        RenderAsset asset = this._reader.Open(new AssetPath(path))
            ?? throw new InvalidOperationException($"The render asset '{path}' is not embedded.");
        using (Stream content = asset.Content)
        using (MemoryStream copy = new MemoryStream())
        {
            content.CopyTo(copy);
            return copy.ToArray();
        }
    }

    #endregion
}
