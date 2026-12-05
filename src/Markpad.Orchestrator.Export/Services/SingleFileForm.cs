namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Collections.Generic;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Embeds everything in the HTML file: images and fonts as <c>data:</c> addresses, scripts inline.
/// </summary>
internal sealed class SingleFileForm : IExportForm
{
    #region Public Properties

    /// <inheritdoc/>
    public IReadOnlyCollection<ExportFile> Files => [];

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public string PlaceImage(string fileName, MediaType contentType, byte[] bytes)
    {
        return DataAddress(contentType.Value, bytes);
    }

    /// <inheritdoc/>
    public string PlaceFont(string fileName, byte[] bytes)
    {
        return DataAddress("font/woff2", bytes);
    }

    /// <inheritdoc/>
    public string PlaceScript(string fileName, string script)
    {
        return "<script>" + ScriptText.Escape(script) + "</script>";
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes a <c>data:</c> address. Base64 has no character that needs encoding in an attribute or a style sheet.
    /// </summary>
    /// <param name="contentType">The media type.</param>
    /// <param name="bytes">The content.</param>
    /// <returns>The address.</returns>
    private static string DataAddress(string contentType, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return "data:" + contentType + ";base64," + Convert.ToBase64String(bytes);
    }

    #endregion
}
