namespace Markpad.Application.Desktop.Pages;

using System;

/// <summary>
/// The addresses the document page lives at. Neither host exists on the network: Markpad answers every request to
/// them itself (docs/SDD.md sections 4.3 and 4.5). On Linux, where WebKit will not intercept https, the page and its
/// images are served from the <c>markpad:</c> scheme instead, at <c>markpad://app/</c> and <c>markpad://resource/</c>.
/// </summary>
internal static class PageAddresses
{
    #region Public Fields

    /// <summary>
    /// The host that serves the page and its scripts and styles.
    /// </summary>
    public const string AppHost = "app.markpad";

    /// <summary>
    /// The host that serves the images a rendered document references, by token.
    /// </summary>
    public const string ResourceHost = "resource.markpad";

    /// <summary>
    /// The address filter for each host, as WebView2 takes it.
    /// </summary>
    public static readonly string[] Filters = ["https://" + AppHost + "/*", "https://" + ResourceHost + "/*"];

    /// <summary>
    /// The document page's address.
    /// </summary>
    public static readonly Uri DocumentPage =
        new Uri(OperatingSystem.IsLinux() ? "markpad://app/document.html" : "https://" + AppHost + "/document.html");

    /// <summary>
    /// The document page's origin, which may read the images the image host serves (PRD EXP-5).
    /// </summary>
    public static readonly string PageOrigin = DocumentPage.GetLeftPart(UriPartial.Authority);

    /// <summary>
    /// The address local images are served under, which the renderer builds image addresses from.
    /// </summary>
    public static readonly Uri ImageBase =
        new Uri(OperatingSystem.IsLinux() ? "markpad://resource/" : "https://" + ResourceHost + "/");

    #endregion Public Fields
}
