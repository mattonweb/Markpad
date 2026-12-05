namespace Markpad.Orchestrator.Export.Services;

using System.Collections.Generic;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Places an export's images, fonts and scripts: inside the HTML file, or in the folder beside it (PRD EXP-1). One
/// instance serves one export.
/// </summary>
internal interface IExportForm
{
    /// <summary>
    /// Gets the files to write beside the HTML file, before it.
    /// </summary>
    IReadOnlyCollection<ExportFile> Files { get; }

    /// <summary>
    /// Places an image.
    /// </summary>
    /// <param name="fileName">The image's file name, which two images may share.</param>
    /// <param name="contentType">The image's media type.</param>
    /// <param name="bytes">The image's bytes.</param>
    /// <returns>The address the HTML uses for the image, encoded for an attribute.</returns>
    string PlaceImage(string fileName, MediaType contentType, byte[] bytes);

    /// <summary>
    /// Places a WOFF2 font. Fonts are named by their content, so a name placed twice is the same font.
    /// </summary>
    /// <param name="fileName">The font's file name.</param>
    /// <param name="bytes">The font's bytes.</param>
    /// <returns>The address the style sheet uses for the font.</returns>
    string PlaceFont(string fileName, byte[] bytes);

    /// <summary>
    /// Places a script and writes the element that runs it.
    /// </summary>
    /// <param name="fileName">The script's file name.</param>
    /// <param name="script">The script's text.</param>
    /// <returns>The <c>script</c> element.</returns>
    string PlaceScript(string fileName, string script);
}
