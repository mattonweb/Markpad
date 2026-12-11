namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The file types a diagram saves as from the viewer (PRD NAV-5).
/// </summary>
internal enum DiagramFormat
{
    /// <summary>
    /// A PNG image, at twice the diagram's own size.
    /// </summary>
    Png,

    /// <summary>
    /// An SVG image, with its labels as SVG text.
    /// </summary>
    Svg,
}
