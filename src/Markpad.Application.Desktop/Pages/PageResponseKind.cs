namespace Markpad.Application.Desktop.Pages;

/// <summary>
/// What a response holds, which decides the headers it is sent with.
/// </summary>
internal enum PageResponseKind
{
    /// <summary>
    /// The document page itself, sent with the Content-Security-Policy.
    /// </summary>
    Page,

    /// <summary>
    /// A script, stylesheet or font the page loads.
    /// </summary>
    Asset,

    /// <summary>
    /// An image a document references. Its address holds a token that changes with the file, so it never goes stale.
    /// </summary>
    Image,
}
