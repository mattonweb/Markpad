namespace Markpad.Orchestrator.Export.Entities;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Where one local image ended up in an export.
/// </summary>
internal sealed record ImagePlacement
{
    /// <summary>
    /// Gets the token the rendered HTML names the image by.
    /// </summary>
    required public ImageToken Token { get; init; }

    /// <summary>
    /// Gets the address the exported HTML uses for the image, already encoded for an attribute.
    /// </summary>
    required public string Address { get; init; }

    /// <summary>
    /// Gets a value indicating whether the image was embedded or copied; <see langword="false"/> when it could not
    /// be read and the address is the document's own link.
    /// </summary>
    required public bool Included { get; init; }
}
