namespace Markpad.Adapter.Settings.Entities;

/// <summary>
/// The JSON shape of the outline's layout in <c>state.json</c>. A file written by hand may leave either value out.
/// </summary>
internal sealed record OutlineEntry
{
    /// <summary>
    /// Gets whether the outline is shown.
    /// </summary>
    public bool? Shown { get; init; }

    /// <summary>
    /// Gets the outline's width in device-independent pixels.
    /// </summary>
    public double? Width { get; init; }
}
