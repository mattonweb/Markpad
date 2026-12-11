namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The user chose to save a diagram from the viewer (PRD NAV-5): the page made the file, and the host asks where to
/// save it and writes it.
/// </summary>
internal sealed record DiagramSaveRequested : PageMessage
{
    /// <summary>
    /// Gets the tab the diagram is in, whose file's name and folder the save dialog suggests.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the file's type.
    /// </summary>
    required public DiagramFormat Format { get; init; }

    /// <summary>
    /// Gets the file's bytes. They are empty when the page could not make the file.
    /// </summary>
    required public byte[] Content { get; init; }
}
