namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Reads a vault's attachment folder from its <c>.obsidian/app.json</c> (PRD IMG-9). Obsidian writes the setting as
/// <c>/</c> for the vault's own folder, <c>./</c> for the note's folder, <c>./name</c> for a folder inside the note's,
/// and <c>name</c> for a folder from the vault's; a vault that never changed it has no setting, which means its own
/// folder.
/// </summary>
internal sealed class VaultReader : IVaultReader
{
    #region Private Fields

    /// <summary>
    /// Finds the vault a document is in.
    /// </summary>
    private readonly VaultRoots _roots;

    /// <summary>
    /// Reads the vault's settings.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="VaultReader"/> class.
    /// </summary>
    /// <param name="roots">Finds the vault a document is in.</param>
    /// <param name="fileSystem">Reads the vault's settings.</param>
    public VaultReader(VaultRoots roots, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._roots = roots;
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public FolderLocation? AttachmentFolderOf(DocumentLocation document)
    {
        string folder = Hrefs.FolderOf(document);
        VaultRoot root = this._roots.Of(folder);
        if (!root.IsVault)
        {
            return null;
        }

        string vault = root.Folder.Value;
        string setting = (this.ReadSetting(vault) ?? "/").Trim();
        string chosen = FolderFor(setting, vault, folder);
        return new FolderLocation(IsInside(chosen, vault) ? chosen : vault);
    }

    /// <inheritdoc/>
    public FolderLocation? VaultFolderOf(DocumentLocation document)
    {
        VaultRoot root = this._roots.Of(Hrefs.FolderOf(document));
        return root.IsVault ? new FolderLocation(root.Folder.Value) : null;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Works out the folder a setting names.
    /// </summary>
    /// <param name="setting">The setting, trimmed.</param>
    /// <param name="vault">The vault's folder.</param>
    /// <param name="folder">The document's folder.</param>
    /// <returns>The folder's full path, or the vault's when the setting cannot name one.</returns>
    private static string FolderFor(string setting, string vault, string folder)
    {
        bool beside = setting == "." || setting.StartsWith("./", StringComparison.Ordinal);
        string relative = beside ? setting.Substring(1).TrimStart('/') : setting.Trim('/');
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(beside ? folder : vault, relative)));
        }
        catch (ArgumentException)
        {
            return vault;
        }
        catch (NotSupportedException)
        {
            return vault;
        }
        catch (PathTooLongException)
        {
            return vault;
        }
    }

    /// <summary>
    /// Tells whether a folder is the vault's or inside it.
    /// </summary>
    /// <param name="folder">The folder's full path.</param>
    /// <param name="vault">The vault's full path.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsInside(string folder, string vault)
    {
        string root = Path.TrimEndingDirectorySeparator(vault);
        return folder.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Reads the attachment setting from a vault's <c>app.json</c>.
    /// </summary>
    /// <param name="vault">The vault's folder.</param>
    /// <returns>The setting, or <see langword="null"/> when there is none or the file cannot be read.</returns>
    private string? ReadSetting(string vault)
    {
        string path = Path.Combine(vault, ".obsidian", "app.json");
        try
        {
            using (JsonDocument settings = JsonDocument.Parse(this._fileSystem.File.ReadAllText(path)))
            {
                JsonElement root = settings.RootElement;
                JsonElement value = default;
                bool found = root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty("attachmentFolderPath", out value) &&
                    value.ValueKind == JsonValueKind.String;
                return found ? value.GetString() : null;
            }
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    #endregion
}
