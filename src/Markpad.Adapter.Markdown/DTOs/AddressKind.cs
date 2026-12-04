namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// What an address in a document points at, before anything checks the disk.
/// </summary>
internal enum AddressKind
{
    /// <summary>
    /// A place in the same document, written <c>#anchor</c>.
    /// </summary>
    Fragment,

    /// <summary>
    /// An <c>http</c> or <c>https</c> address.
    /// </summary>
    Web,

    /// <summary>
    /// A <c>mailto</c> address.
    /// </summary>
    Mail,

    /// <summary>
    /// A local file: a relative path, a drive path or a <c>file:</c> address.
    /// </summary>
    Local,

    /// <summary>
    /// A relative path in a document that has no location to resolve it against.
    /// </summary>
    Unresolvable,

    /// <summary>
    /// Anything Markpad will not follow: another scheme, a network path, or a path Windows cannot name.
    /// </summary>
    Blocked,
}
