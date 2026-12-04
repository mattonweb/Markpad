namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// The images of one document's latest render and of the render before it. The page may still be showing the
/// previous render while the latest one arrives, so both open.
/// </summary>
internal sealed record ImageGenerations
{
    /// <summary>
    /// Gets the images of the latest render.
    /// </summary>
    required public CataloguedImage[] Current { get; init; }

    /// <summary>
    /// Gets the images of the render before it.
    /// </summary>
    required public CataloguedImage[] Previous { get; init; }
}
