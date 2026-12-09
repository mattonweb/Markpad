namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Saves pasted and dropped images into the attachment folder of a tab's document, and writes the Markdown that links
/// to each (PRD IMG-9, docs/SDD.md section 4.5): in an Obsidian vault, the folder the vault's settings name; anywhere
/// else, the folder the <c>attachmentFolder</c> setting names beside the document, <c>assets</c> by default. A dropped
/// file whose path the host knows is linked where it is when it is already in the document's folder or vault, and
/// copied into the attachment folder only from outside (PRD IMG-11). The link is an ordinary Markdown link from the
/// document's folder, which Obsidian reads too.
/// </summary>
internal sealed class Attachments : IAttachments
{
    /// <summary>
    /// The largest image saved: 50 MB.
    /// </summary>
    public const int MostBytes = 50 * 1024 * 1024;

    #region Private Fields

    /// <summary>
    /// The extensions of the image types Markpad shows.
    /// </summary>
    private static readonly FrozenSet<string> ImageExtensions =
        new[] { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".bmp", ".avif" }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The characters a link's address percent-encodes, so the address stays one Markdown link.
    /// </summary>
    private static readonly KeyValuePair<string, string>[] AddressEscapes =
    [
        new KeyValuePair<string, string>("%", "%25"),
        new KeyValuePair<string, string>(" ", "%20"),
        new KeyValuePair<string, string>("#", "%23"),
        new KeyValuePair<string, string>("(", "%28"),
        new KeyValuePair<string, string>(")", "%29"),
    ];

    /// <summary>
    /// Finds the tab's document.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// Writes each image under a free name.
    /// </summary>
    private readonly IAttachmentWriter _writer;

    /// <summary>
    /// Gives the time a pasted image is named after.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Finds the attachment folder of the vault a document is in.
    /// </summary>
    private readonly IVaultReader _vaults;

    /// <summary>
    /// Gives the attachment folder outside a vault.
    /// </summary>
    private readonly ISettingsStore _settings;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="Attachments"/> class.
    /// </summary>
    /// <param name="workspace">Finds the tab's document.</param>
    /// <param name="writer">Writes each image under a free name.</param>
    /// <param name="time">Gives the time a pasted image is named after.</param>
    /// <param name="vaults">Finds the attachment folder of the vault a document is in.</param>
    /// <param name="settings">Gives the attachment folder outside a vault.</param>
    public Attachments(
        IWorkspace workspace,
        IAttachmentWriter writer,
        TimeProvider time,
        IVaultReader vaults,
        ISettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(vaults);
        ArgumentNullException.ThrowIfNull(settings);
        this._workspace = workspace;
        this._writer = writer;
        this._time = time;
        this._vaults = vaults;
        this._settings = settings;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<AttachOutcome> AttachAsync(
        TabId tab,
        string? fileName,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        TabSnapshot? snapshot = this._workspace.Tabs.FirstOrDefault(open => open.Id == tab);
        AttachmentName? name = fileName is null ? this.PastedName() : DroppedName(fileName);
        AttachStatus status = StatusBefore(snapshot, name is { } named && IsImage(named.Value), content.Length);
        if (status != AttachStatus.Attached || snapshot?.Path is not { } document || name is not { } chosen)
        {
            return new AttachOutcome { Status = status };
        }

        DocumentPath? written = await this._writer
            .WriteAsync(this.AttachmentFolderOf(document), chosen, content, cancellationToken)
            .ConfigureAwait(false);
        return Linked(written, document);
    }

    /// <inheritdoc/>
    public async Task<AttachOutcome> LinkAsync(
        TabId tab,
        DocumentPath file,
        CancellationToken cancellationToken = default)
    {
        TabSnapshot? snapshot = this._workspace.Tabs.FirstOrDefault(open => open.Id == tab);
        AttachStatus status = StatusBefore(snapshot, image: true, length: 0);
        if (status != AttachStatus.Attached || snapshot?.Path is not { } document)
        {
            return new AttachOutcome { Status = status };
        }

        if (this.IsTheDocuments(file, document))
        {
            return Linked(file, document);
        }

        AttachmentName name = DroppedName(Path.GetFileName(file.Value));
        DocumentPath? copied = await this._writer
            .CopyAsync(this.AttachmentFolderOf(document), name, file, cancellationToken)
            .ConfigureAwait(false);
        return Linked(copied, document);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Decides whether an image can be saved, before anything is written.
    /// </summary>
    /// <param name="tab">The tab, if it is open.</param>
    /// <param name="image">Whether the file is an image Markpad shows, or a dropped file of any type.</param>
    /// <param name="length">The image's size in bytes.</param>
    /// <returns><see cref="AttachStatus.Attached"/> when it can be, or why not.</returns>
    private static AttachStatus StatusBefore(TabSnapshot? tab, bool image, int length)
    {
        if (tab is null)
        {
            return AttachStatus.UnknownTab;
        }

        if (tab.Path is null)
        {
            return AttachStatus.Untitled;
        }

        if (!image)
        {
            return AttachStatus.NotAnImage;
        }

        return length > MostBytes ? AttachStatus.TooLarge : AttachStatus.Attached;
    }

    /// <summary>
    /// Names a dropped file as it was named, with each character a file name cannot hold made a hyphen.
    /// </summary>
    /// <param name="fileName">The dropped file's name.</param>
    /// <returns>The name.</returns>
    private static AttachmentName DroppedName(string fileName)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string cleaned = new string(fileName.Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim().TrimEnd('.');
        string extension = Path.GetExtension(cleaned);
        string stem = Path.GetFileNameWithoutExtension(cleaned).Trim();
        string unnamed = IsImage(cleaned) ? "image" : "file";
        return new AttachmentName((stem.Length > 0 ? stem : unnamed) + extension);
    }

    /// <summary>
    /// Tells whether a file's name ends in an image type Markpad shows.
    /// </summary>
    /// <param name="fileName">The name.</param>
    /// <returns>Whether it does.</returns>
    private static bool IsImage(string fileName)
    {
        return ImageExtensions.Contains(Path.GetExtension(fileName));
    }

    /// <summary>
    /// Makes the outcome for a file saved, copied or linked where it is.
    /// </summary>
    /// <param name="file">The file, or <see langword="null"/> when the write or copy was refused.</param>
    /// <param name="document">The document the link is in.</param>
    /// <returns>The outcome.</returns>
    private static AttachOutcome Linked(DocumentPath? file, DocumentPath document)
    {
        string beside = Path.GetDirectoryName(document.Value) ?? document.Value;
        if (file is not { } linked)
        {
            return new AttachOutcome { Status = AttachStatus.Refused };
        }

        return new AttachOutcome
        {
            Status = AttachStatus.Attached,
            Path = linked,
            Markdown = MarkdownFor(linked, beside),
            IsImage = IsImage(linked.Value),
        };
    }

    /// <summary>
    /// Writes the Markdown that links a file from the document's folder, each part of the address encoded and joined
    /// with <c>/</c>: an image to show, with its name without the extension as the alternative text, and any other
    /// file with its whole name as the link's text.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="documentFolder">The document's folder.</param>
    /// <returns>The Markdown.</returns>
    private static string MarkdownFor(DocumentPath file, string documentFolder)
    {
        string name = Path.GetFileName(file.Value);
        bool image = IsImage(name);
        string shown = image ? Path.GetFileNameWithoutExtension(name) : name;
        string text = new string(shown.Where(c => c != '[' && c != ']').ToArray());
        string[] parts = Path.GetRelativePath(documentFolder, file.Value).Split(Path.DirectorySeparatorChar);
        string address = string.Join('/', parts.Select(EscapeAddressPart));
        return (image ? "!" : string.Empty) + "[" + text + "](" + address + ")";
    }

    /// <summary>
    /// Tells whether a path is a folder's or inside it, ignoring case as Windows does.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="folder">The folder's full path.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsInside(string path, string folder)
    {
        string root = Path.TrimEndingDirectorySeparator(folder);
        return path.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Encodes the characters in one part of a link's address that would end the link or change its meaning.
    /// </summary>
    /// <param name="part">A folder's or the file's name.</param>
    /// <returns>The encoded part.</returns>
    private static string EscapeAddressPart(string part)
    {
        return AddressEscapes.Aggregate(
            part,
            (escaped, escape) => escaped.Replace(escape.Key, escape.Value, StringComparison.Ordinal));
    }

    /// <summary>
    /// Finds the folder new files go in: the vault's attachment folder in a vault, and the setting's folder beside the
    /// document anywhere else.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The folder.</returns>
    private FolderPath AttachmentFolderOf(DocumentPath document)
    {
        string beside = Path.GetDirectoryName(document.Value) ?? document.Value;
        FolderLocation? vaultFolder = this._vaults.AttachmentFolderOf(new DocumentLocation(document.Value));
        return new FolderPath(vaultFolder?.Value ?? Path.Combine(beside, this._settings.Current.AttachmentFolder.Value));
    }

    /// <summary>
    /// Tells whether a dropped file is already the document's: in its folder or below it, or in its vault.
    /// </summary>
    /// <param name="file">The dropped file.</param>
    /// <param name="document">The document.</param>
    /// <returns>Whether it is, so it is linked where it is.</returns>
    private bool IsTheDocuments(DocumentPath file, DocumentPath document)
    {
        string beside = Path.GetDirectoryName(document.Value) ?? document.Value;
        FolderLocation? vault = this._vaults.VaultFolderOf(new DocumentLocation(document.Value));
        string path = Path.GetFullPath(file.Value);
        return IsInside(path, beside) || (vault is { } root && IsInside(path, root.Value));
    }

    /// <summary>
    /// Names a pasted image after the local time, as <c>Pasted image 20261205141500.png</c>.
    /// </summary>
    /// <returns>The name.</returns>
    private AttachmentName PastedName()
    {
        DateTimeOffset now = this._time.GetLocalNow();
        return new AttachmentName(string.Create(CultureInfo.InvariantCulture, $"Pasted image {now:yyyyMMddHHmmss}.png"));
    }

    #endregion
}
