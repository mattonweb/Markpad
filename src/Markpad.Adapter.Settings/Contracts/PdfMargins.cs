namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The margins around each page of a PDF export: the <c>pdfMargins</c> setting (PRD EXP-4).
/// </summary>
public enum PdfMargins
{
    /// <summary>
    /// 10 mm on every side, written <c>normal</c>: the default, and what WebView2 used before the setting.
    /// </summary>
    Normal,

    /// <summary>
    /// 6 mm on every side, written <c>narrow</c>.
    /// </summary>
    Narrow,

    /// <summary>
    /// 25 mm on every side, written <c>wide</c>.
    /// </summary>
    Wide,

    /// <summary>
    /// The margins the <c>pdfMarginSides</c> setting gives, side by side, written <c>custom</c>.
    /// </summary>
    Custom,
}
