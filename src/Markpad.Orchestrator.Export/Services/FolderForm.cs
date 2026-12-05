namespace Markpad.Orchestrator.Export.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Export.Entities;

/// <summary>
/// Copies images, fonts and scripts into a folder beside the HTML file, named after it with <c>_files</c> added, as
/// browsers do when they save a page: <c>images/</c>, <c>fonts/</c> and the scripts at its top.
/// </summary>
internal sealed class FolderForm : IExportForm
{
    #region Private Fields

    /// <summary>
    /// The folder's name, which every address starts with.
    /// </summary>
    private readonly ExportFolder _folder;

    /// <summary>
    /// The files placed so far, by their path inside the folder, compared as Windows compares file names.
    /// </summary>
    private readonly Dictionary<string, ExportFile> _files =
        new Dictionary<string, ExportFile>(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderForm"/> class.
    /// </summary>
    /// <param name="target">The HTML file the folder goes beside.</param>
    public FolderForm(DocumentPath target)
    {
        string name = Path.GetFileNameWithoutExtension(target.Value) + "_files";
        string parent = Path.GetDirectoryName(target.Value) ?? string.Empty;
        this._folder = new ExportFolder { Name = name, Path = Path.Combine(parent, name) };
    }

    #endregion

    #region Public Properties

    /// <inheritdoc/>
    public IReadOnlyCollection<ExportFile> Files => this._files.Values;

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public string PlaceImage(string fileName, MediaType contentType, byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return this.Place("images/" + this.UniqueName("images/", fileName), bytes);
    }

    /// <inheritdoc/>
    public string PlaceFont(string fileName, byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return this.Place("fonts/" + fileName, bytes);
    }

    /// <inheritdoc/>
    public string PlaceScript(string fileName, string script)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(script);
        string address = this.Place(fileName, Encoding.UTF8.GetBytes(script));
        return "<script src=\"" + address + "\"></script>";
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Adds a file and gets its address, relative to the HTML file.
    /// </summary>
    /// <param name="relative">The file's path inside the folder, with forward slashes.</param>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The address, with each part escaped.</returns>
    private string Place(string relative, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        string path = Path.Combine(this._folder.Path, relative.Replace('/', Path.DirectorySeparatorChar));
        this._files[relative] = new ExportFile { Path = new DocumentPath(path), Bytes = bytes };
        IEnumerable<string> parts = (this._folder.Name + "/" + relative).Split('/').Select(Uri.EscapeDataString);
        return string.Join('/', parts);
    }

    /// <summary>
    /// Gets a name no file placed so far in a subfolder has: the name itself, or the name with <c>-2</c>, <c>-3</c>
    /// and so on before its extension, so two images that share a name do not overwrite each other.
    /// </summary>
    /// <param name="subfolder">The subfolder, ending in a slash.</param>
    /// <param name="fileName">The file's own name.</param>
    /// <returns>The unique name.</returns>
    private string UniqueName(string subfolder, string fileName)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);
        return Enumerable.Range(1, int.MaxValue - 1)
            .Select(number => number == 1 ? fileName : stem + "-" + number + extension)
            .First(name => !this._files.ContainsKey(subfolder + name));
    }

    #endregion
}
