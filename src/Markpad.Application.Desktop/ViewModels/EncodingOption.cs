namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One encoding the status bar's encoding menu offers, to save a tab in (PRD EDIT-10) or to read its file in again
/// (PRD EDIT-16): its name and what a save writes.
/// </summary>
internal sealed record EncodingOption
{
    /// <summary>
    /// Gets the name the menu and the status bar show, such as "UTF-8 with BOM".
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets the encoding.
    /// </summary>
    required public CodePage Encoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether a save starts the file with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Says whether a format is written as this option writes it.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>Whether its encoding and byte-order mark are this option's.</returns>
    public bool Matches(TextFormat? format)
    {
        return format is not null && format.Encoding == this.Encoding && format.ByteOrderMark == this.ByteOrderMark;
    }
}
