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
/// else, the folder the <c>attachmentFolder</c> setting names beside the document, <c>assets</c> by default. The link
/// is an ordinary Markdown link from the document's folder, which Obsidian reads too.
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
        AttachStatus status = StatusBefore(snapshot, name, content.Length);
        if (status != AttachStatus.Attached || snapshot?.Path is not { } document || name is not { } chosen)
        {
            return new AttachOutcome { Status = status };
        }

        string beside = Path.GetDirectoryName(document.Value) ?? document.Value;
        FolderLocation? vaultFolder = this._vaults.AttachmentFolderOf(new DocumentLocation(document.Value));
        string outside = Path.Combine(beside, this._settings.Current.AttachmentFolder.Value);
        FolderPath folder = new FolderPath(vaultFolder?.Value ?? outside);
        DocumentPath? written = await this._writer.WriteAsync(folder, chosen, content, cancellationToken)
            .ConfigureAwait(false);
        return written is { } file
            ? new AttachOutcome { Status = AttachStatus.Attached, Path = file, Markdown = MarkdownFor(file, beside) }
            : new AttachOutcome { Status = AttachStatus.Refused };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Decides whether an image can be saved, before anything is written.
    /// </summary>
    /// <param name="tab">The tab, if it is open.</param>
    /// <param name="name">The image's name, if it is one Markpad shows.</param>
    /// <param name="length">The image's size in bytes.</param>
    /// <returns><see cref="AttachStatus.Attached"/> when it can be, or why not.</returns>
    private static AttachStatus StatusBefore(TabSnapshot? tab, AttachmentName? name, int length)
    {
        if (tab is null)
        {
            return AttachStatus.UnknownTab;
        }

        if (tab.Path is null)
        {
            return AttachStatus.Untitled;
        }

        if (name is null)
        {
            return AttachStatus.NotAnImage;
        }

        return length > MostBytes ? AttachStatus.TooLarge : AttachStatus.Attached;
    }

    /// <summary>
    /// Names a dropped file as it was named, with each character a file name cannot hold made a hyphen.
    /// </summary>
    /// <param name="fileName">The dropped file's name, which the page reports.</param>
    /// <returns>The name, or <see langword="null"/> when it is not an image Markpad shows.</returns>
    private static AttachmentName? DroppedName(string fileName)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string cleaned = new string(fileName.Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim().TrimEnd('.');
        string extension = Path.GetExtension(cleaned);
        string stem = Path.GetFileNameWithoutExtension(cleaned).Trim();
        string named = stem.Length == 0 ? "image" : stem;
        return ImageExtensions.Contains(extension) ? new AttachmentName(named + extension) : null;
    }

    /// <summary>
    /// Writes the Markdown that shows a saved image: its name without the extension as the alternative text, and its
    /// path from the document's folder as the address, each part encoded and joined with <c>/</c>.
    /// </summary>
    /// <param name="file">The saved image.</param>
    /// <param name="documentFolder">The document's folder.</param>
    /// <returns>The Markdown.</returns>
    private static string MarkdownFor(DocumentPath file, string documentFolder)
    {
        string name = Path.GetFileName(file.Value);
        string text = new string(Path.GetFileNameWithoutExtension(name).Where(c => c != '[' && c != ']').ToArray());
        string[] parts = Path.GetRelativePath(documentFolder, file.Value).Split(Path.DirectorySeparatorChar);
        string address = string.Join('/', parts.Select(EscapeAddressPart));
        return "![" + text + "](" + address + ")";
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
