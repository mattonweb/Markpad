namespace Markpad.Application.Desktop.Views;

using System;
using System.Globalization;
using System.Text;
using Avalonia.Input;

/// <summary>
/// Writes HTML in the form the system clipboard takes it (PRD EXP-5). Windows takes the format it calls
/// <c>HTML Format</c>: UTF-8 behind a header that gives the byte offsets of the document and of the fragment in it,
/// which is what a paste takes. Linux takes the HTML itself, as <c>text/html</c>.
/// </summary>
internal static class ClipboardHtml
{
    /// <summary>
    /// The header, with the four byte offsets each written in ten digits, so its own length never changes.
    /// </summary>
    private const string Header =
        "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";

    /// <summary>
    /// What comes before the fragment.
    /// </summary>
    private const string Before = "<html><body>\r\n<!--StartFragment-->";

    /// <summary>
    /// What comes after the fragment.
    /// </summary>
    private const string After = "<!--EndFragment-->\r\n</body></html>";

    #region Properties

    /// <summary>
    /// Gets the clipboard format HTML goes in on this system.
    /// </summary>
    public static DataFormat<byte[]> Format { get; } =
        DataFormat.CreateBytesPlatformFormat(OperatingSystem.IsWindows() ? "HTML Format" : "text/html");

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Writes HTML as this system's clipboard takes it.
    /// </summary>
    /// <param name="html">The HTML fragment.</param>
    /// <returns>The clipboard's bytes.</returns>
    public static byte[] Bytes(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        return OperatingSystem.IsWindows() ? WindowsFormat(html) : Encoding.UTF8.GetBytes(html);
    }

    /// <summary>
    /// Writes HTML in Windows' <c>HTML Format</c>.
    /// </summary>
    /// <param name="html">The HTML fragment.</param>
    /// <returns>The format's bytes.</returns>
    public static byte[] WindowsFormat(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        int startHtml = Encoding.UTF8.GetByteCount(Write(0, 0, 0, 0));
        int startFragment = startHtml + Encoding.UTF8.GetByteCount(Before);
        int endFragment = startFragment + Encoding.UTF8.GetByteCount(html);
        int endHtml = endFragment + Encoding.UTF8.GetByteCount(After);
        return Encoding.UTF8.GetBytes(Write(startHtml, endHtml, startFragment, endFragment) + Before + html + After);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes the header.
    /// </summary>
    /// <param name="startHtml">Where the document starts.</param>
    /// <param name="endHtml">Where the document ends.</param>
    /// <param name="startFragment">Where the fragment starts.</param>
    /// <param name="endFragment">Where the fragment ends.</param>
    /// <returns>The header.</returns>
    private static string Write(int startHtml, int endHtml, int startFragment, int endFragment)
    {
        return string.Format(CultureInfo.InvariantCulture, Header, startHtml, endHtml, startFragment, endFragment);
    }

    #endregion Private Methods
}
