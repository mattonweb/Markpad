namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Whether the window shows the outline, and how wide, as the user last left it.
/// </summary>
public sealed record OutlineLayout
{
    /// <summary>
    /// The layout of a first run: shown, at the default width.
    /// </summary>
    public static readonly OutlineLayout Default = new OutlineLayout { Shown = true, Width = OutlineWidth.Default };

    /// <summary>
    /// Gets a value indicating whether the outline is shown.
    /// </summary>
    required public bool Shown { get; init; }

    /// <summary>
    /// Gets the outline's width, kept while it is hidden so it comes back as it was.
    /// </summary>
    required public OutlineWidth Width { get; init; }
}
