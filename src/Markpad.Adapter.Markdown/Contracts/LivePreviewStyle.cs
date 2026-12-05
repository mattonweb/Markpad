namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A stretch of text shown in a style, such as bold or a level 2 heading. The text itself stays visible.
/// </summary>
public sealed record LivePreviewStyle : LivePreviewEntry
{
    /// <summary>
    /// Gets the style.
    /// </summary>
    required public LivePreviewStyleKind Kind { get; init; }

    /// <summary>
    /// Gets the address a <see cref="LivePreviewStyleKind.Link"/>, <see cref="LivePreviewStyleKind.WikiLink"/> or
    /// <see cref="LivePreviewStyleKind.UnresolvedLink"/> leads to, exactly as Read mode's HTML carries it in
    /// <c>href</c>, so a Ctrl+click reports the same address a click in Read mode does. <see langword="null"/> for
    /// every other style.
    /// </summary>
    public LinkAddress? Address { get; init; }

    /// <summary>
    /// Gets the kind of a <see cref="LivePreviewStyleKind.Callout"/>, which picks its colors. <see langword="null"/>
    /// for every other style.
    /// </summary>
    public CalloutKind? Callout { get; init; }
}
