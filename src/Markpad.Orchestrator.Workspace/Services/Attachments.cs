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
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Saves pasted and dropped images into the <c>assets</c> folder beside a tab's document, and writes the Markdown
/// that links to each (PRD IMG-9, docs/SDD.md section 4.5).
/// </summary>
internal sealed class Attachments : IAttachments
{
    /// <summary>
    /// The attachment folder's name, beside the document. It becomes the <c>attachmentFolder</c> setting in
    /// milestone 8.
    /// </summary>
    public const string FolderName = "assets";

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

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="Attachments"/> class.
    /// </summary>
    /// <param name="workspace">Finds the tab's document.</param>
    /// <param name="writer">Writes each image under a free name.</param>
    /// <param name="time">Gives the time a pasted image is named after.</param>
    public Attachments(IWorkspace workspace, IAttachmentWriter writer, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(time);
        this._workspace = workspace;
        this._writer = writer;
        this._time = time;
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
        FolderPath folder = new FolderPath(Path.Combine(beside, FolderName));
        DocumentPath? written = await this._writer.WriteAsync(folder, chosen, content, cancellationToken)
            .ConfigureAwait(false);
        return written is { } file
            ? new AttachOutcome { Status = AttachStatus.Attached, Path = file, Markdown = MarkdownFor(file) }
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
    /// path from the document's folder as the address.
    /// </summary>
    /// <param name="file">The saved image.</param>
    /// <returns>The Markdown.</returns>
    private static string MarkdownFor(DocumentPath file)
    {
        string name = Path.GetFileName(file.Value);
        string text = new string(Path.GetFileNameWithoutExtension(name).Where(c => c != '[' && c != ']').ToArray());
        string address = AddressEscapes.Aggregate(
            name,
            (escaped, escape) => escaped.Replace(escape.Key, escape.Value, StringComparison.Ordinal));
        return "![" + text + "](" + FolderName + "/" + address + ")";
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
