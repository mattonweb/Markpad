namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Whether the window shows the outline, and how wide, as the user last left it.
/// </summary>
public sealed record OutlineLayout
{
    /// <summary>
    /// The layout of a first run: hidden until the title bar's button shows it, since most people write without it,
    /// at the default width it then opens at.
    /// </summary>
    public static readonly OutlineLayout Default = new OutlineLayout { Shown = false, Width = OutlineWidth.Default };

    /// <summary>
    /// Gets a value indicating whether the outline is shown.
    /// </summary>
    required public bool Shown { get; init; }

    /// <summary>
    /// Gets the outline's width, kept while it is hidden so it comes back as it was.
    /// </summary>
    required public OutlineWidth Width { get; init; }
}
