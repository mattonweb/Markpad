namespace Markpad.Adapter.Markdown.DTOs;

using System;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// An address from a document, classified, with its full path or web address where it has one.
/// </summary>
internal sealed record ResolvedAddress
{
    /// <summary>
    /// Gets what the address points at.
    /// </summary>
    required public AddressKind Kind { get; init; }

    /// <summary>
    /// Gets the full path, for a <see cref="AddressKind.Local"/> address only.
    /// </summary>
    public FilePath? Path { get; init; }

    /// <summary>
    /// Gets the address, for a <see cref="AddressKind.Web"/> or <see cref="AddressKind.Mail"/> address only.
    /// </summary>
    public Uri? WebAddress { get; init; }
}
