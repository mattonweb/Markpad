namespace Markpad.Orchestrator.Workspace.Entities;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// One tab's document session: the authoritative text, its version, the text last loaded or saved, and what the
/// workspace knows of the file on disk (docs/SDD.md section 5.3). Each change makes a new value.
/// </summary>
internal sealed record DocumentSession
{
    /// <summary>
    /// Gets the tab's identifier.
    /// </summary>
    required public TabId Id { get; init; }

    /// <summary>
    /// Gets the file's real path, or <see langword="null"/> for an untitled tab.
    /// </summary>
    public DocumentPath? Path { get; init; }

    /// <summary>
    /// Gets the text and its line endings, or <see langword="null"/> while a restored tab is not loaded.
    /// </summary>
    public DocumentText? Text { get; init; }

    /// <summary>
    /// Gets the text and line endings last loaded or saved, or <see langword="null"/> for a tab never saved.
    /// </summary>
    public DocumentText? Baseline { get; init; }

    /// <summary>
    /// Gets the version of <see cref="Text"/>.
    /// </summary>
    required public TextVersion Version { get; init; }

    /// <summary>
    /// Gets the file's encoding and byte-order mark, which a save keeps.
    /// </summary>
    required public CodePage Encoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file starts with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Gets the encoding the file was last loaded or saved in, which a different <see cref="Encoding"/> changes.
    /// </summary>
    required public CodePage SavedEncoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file last loaded or saved started with a byte-order mark.
    /// </summary>
    required public bool SavedByteOrderMark { get; init; }

    /// <summary>
    /// Gets the encoding the user reopened the file in, which every later read of it uses, or <see langword="null"/>
    /// when Markpad detects it (PRD EDIT-16).
    /// </summary>
    public CodePage? ReadAs { get; init; }

    /// <summary>
    /// Gets the ending the first new line takes if the file turns out to have no line breaks, for a tab whose text is
    /// not loaded (PRD EDIT-17).
    /// </summary>
    public LineEnding FirstEnding { get; init; } = LineEnding.CarriageReturnLineFeed;

    /// <summary>
    /// Gets the hash of the file as last loaded or saved, or <see langword="null"/> for a tab never saved.
    /// </summary>
    public ContentHash? Hash { get; init; }

    /// <summary>
    /// Gets the hash of the file as last seen on disk, which a change must differ from to be acted on.
    /// </summary>
    public ContentHash? DiskHash { get; init; }

    /// <summary>
    /// Gets how the file on disk relates to the text.
    /// </summary>
    required public DiskState Disk { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file opened read-only.
    /// </summary>
    required public bool ReadOnly { get; init; }

    /// <summary>
    /// Gets a value indicating whether a restored tab's store says it had unsaved text.
    /// </summary>
    required public bool HadUnsavedText { get; init; }

    /// <summary>
    /// Gets how the tab shows its document.
    /// </summary>
    required public TabMode Mode { get; init; }

    /// <summary>
    /// Gets the cursor's position.
    /// </summary>
    required public TextPosition Cursor { get; init; }

    /// <summary>
    /// Gets the position of the first line in view.
    /// </summary>
    required public TextPosition ScrollTop { get; init; }

    /// <summary>
    /// Gets the tab's place in the tab strip.
    /// </summary>
    required public int Order { get; init; }

    /// <summary>
    /// Gets a value indicating whether the tab is the selected one.
    /// </summary>
    required public bool Selected { get; init; }

    /// <summary>
    /// Gets a value indicating whether the text differs from the text last loaded or saved. An untitled tab is
    /// modified once it has any text, and a restored tab not yet loaded is modified when its store says it had unsaved
    /// text, so the tab shows its dot and closing it asks first. A different encoding or byte-order mark from the
    /// file's, chosen in the status bar, is a change too. Strings compare their lengths before their characters.
    /// </summary>
    public bool Modified
    {
        get
        {
            if (this.Text is null)
            {
                return this.HadUnsavedText;
            }

            if (this.Baseline is null)
            {
                return this.Text.Text.Value.Length > 0;
            }

            bool reencoded = this.Encoding != this.SavedEncoding || this.ByteOrderMark != this.SavedByteOrderMark;
            return reencoded || this.TextModified;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the text or its line endings differ from those last loaded or saved, whatever
    /// the encoding: what reading the file again would lose.
    /// </summary>
    public bool TextModified => this.Text is not null
        && this.Baseline is not null
        && (this.Text.Text != this.Baseline.Text || !this.Text.LineEndings.WritesAs(this.Baseline.LineEndings));

    /// <summary>
    /// Gets the ending the next new line takes: the text's, or the one kept for it until it is loaded.
    /// </summary>
    public LineEnding NextEnding => this.Text?.LineEndings.Next ?? this.FirstEnding;

    /// <summary>
    /// Gets the format a save writes.
    /// </summary>
    public TextFormat Format => new TextFormat
    {
        Encoding = this.Encoding,
        ByteOrderMark = this.ByteOrderMark,
        LineEndings = this.Text?.LineEndings ?? LineEndings.None,
    };
}
