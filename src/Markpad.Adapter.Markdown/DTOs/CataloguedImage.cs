namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One image a render issued a token for, and the file the token opens.
/// </summary>
internal sealed record CataloguedImage
{
    /// <summary>
    /// Gets the token in the image's address.
    /// </summary>
    required public ImageToken Token { get; init; }

    /// <summary>
    /// Gets the file the token opens.
    /// </summary>
    required public FilePath Path { get; init; }
}
