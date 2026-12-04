namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// What a link in a rendered document leads to, which decides what clicking it does.
/// </summary>
public enum LinkKind
{
    /// <summary>
    /// A place in the same document, written <c>#anchor</c>. The page scrolls to it.
    /// </summary>
    Anchor,

    /// <summary>
    /// An <c>http</c>, <c>https</c> or <c>mailto</c> address, opened by Windows after the user confirms it.
    /// </summary>
    Web,

    /// <summary>
    /// A Markdown file that exists, opened in Markpad.
    /// </summary>
    Document,

    /// <summary>
    /// Any other file that exists, opened by Windows after the user confirms it.
    /// </summary>
    File,

    /// <summary>
    /// A relative address with no file behind it, or one in a document that has no location yet.
    /// </summary>
    Unresolved,
}
