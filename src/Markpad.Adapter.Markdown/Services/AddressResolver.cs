namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Classifies a link or image address from a document and, for a local file, works out its full path. Nothing here
/// touches the disk; callers check whether the file exists.
/// </summary>
/// <remarks>
/// Addresses arrive as the HTML holds them, so Markdig's percent-encoding (<c>%20</c> for a space, <c>%5C</c> for a
/// backslash) is decoded before a path is built. A network path, written <c>\\server</c> or <c>//server</c>, is
/// blocked: reading one would make Windows sign in to whatever server a document names.
/// </remarks>
internal static class AddressResolver
{
    #region Public Methods

    /// <summary>
    /// Classifies one address.
    /// </summary>
    /// <param name="address">The address as the HTML holds it.</param>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <returns>The classified address.</returns>
    public static ResolvedAddress Resolve(string address, DocumentLocation? location)
    {
        ArgumentNullException.ThrowIfNull(address);
        string trimmed = address.Trim();
        string decoded = Uri.UnescapeDataString(trimmed);
        if (trimmed.StartsWith('#'))
        {
            return new ResolvedAddress { Kind = AddressKind.Fragment };
        }

        if (IsNetworkPath(trimmed) || IsNetworkPath(decoded))
        {
            return Blocked();
        }

        if (IsDrivePath(decoded))
        {
            return Local(decoded);
        }

        string? scheme = SchemeOf(decoded);
        if (scheme is not null)
        {
            return ResolveScheme(scheme, trimmed);
        }

        return ResolveRelative(trimmed, location);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives the result for an address Markpad will not follow.
    /// </summary>
    /// <returns>A blocked address.</returns>
    private static ResolvedAddress Blocked()
    {
        return new ResolvedAddress { Kind = AddressKind.Blocked };
    }

    /// <summary>
    /// Tells whether a path names another computer.
    /// </summary>
    /// <param name="text">The address.</param>
    /// <returns><see langword="true"/> for <c>\\server</c> and <c>//server</c>.</returns>
    private static bool IsNetworkPath(string text)
    {
        return text.StartsWith(@"\\", StringComparison.Ordinal) || text.StartsWith("//", StringComparison.Ordinal);
    }

    /// <summary>
    /// Tells whether an address is a Windows drive path, such as <c>C:\notes\a.png</c> or <c>C:/notes/a.png</c>.
    /// </summary>
    /// <param name="text">The decoded address.</param>
    /// <returns><see langword="true"/> for a drive path.</returns>
    private static bool IsDrivePath(string text)
    {
        return text.Length >= 3 && char.IsAsciiLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/');
    }

    /// <summary>
    /// Reads an address's scheme. A single letter before the colon is a drive, not a scheme.
    /// </summary>
    /// <param name="text">The decoded address.</param>
    /// <returns>The scheme in lowercase, or <see langword="null"/> when the address has none.</returns>
    private static string? SchemeOf(string text)
    {
        int colon = text.IndexOf(':', StringComparison.Ordinal);
        if (colon < 2)
        {
            return null;
        }

        string candidate = text.Substring(0, colon);
        bool isScheme = char.IsAsciiLetter(candidate[0]) && candidate.All(IsSchemeCharacter);
        return isScheme ? candidate.ToLowerInvariant() : null;
    }

    /// <summary>
    /// Tells whether a character may appear in a URI scheme.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a letter, digit, <c>+</c>, <c>.</c> or <c>-</c>.</returns>
    private static bool IsSchemeCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '+' || character == '.' || character == '-';
    }

    /// <summary>
    /// Cuts the query and fragment from a relative address, which name nothing on disk.
    /// </summary>
    /// <param name="text">The address as the HTML holds it.</param>
    /// <returns>The path part.</returns>
    private static string PathPartOf(string text)
    {
        int end = text.IndexOfAny(['?', '#']);
        return end < 0 ? text : text.Substring(0, end);
    }

    /// <summary>
    /// Gives the result for a web or mail address.
    /// </summary>
    /// <param name="kind">Web or mail.</param>
    /// <param name="text">The address as the HTML holds it.</param>
    /// <returns>The address, or a blocked result when it is not a well-formed absolute address.</returns>
    private static ResolvedAddress Absolute(AddressKind kind, string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? address))
        {
            return Blocked();
        }

        return new ResolvedAddress { Kind = kind, WebAddress = address };
    }

    /// <summary>
    /// Classifies an address that has a scheme.
    /// </summary>
    /// <param name="scheme">The scheme, in lowercase.</param>
    /// <param name="text">The address as the HTML holds it.</param>
    /// <returns>The classified address.</returns>
    private static ResolvedAddress ResolveScheme(string scheme, string text)
    {
        return scheme switch
        {
            "http" or "https" =>
                Absolute(AddressKind.Web, text),
            "mailto" =>
                Absolute(AddressKind.Mail, text),
            "file" =>
                ResolveFileAddress(text),
            _ =>
                Blocked(),
        };
    }

    /// <summary>
    /// Classifies a <c>file:</c> address.
    /// </summary>
    /// <param name="text">The address as the HTML holds it.</param>
    /// <returns>The local file, or a blocked result for a malformed or network address.</returns>
    private static ResolvedAddress ResolveFileAddress(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? address) || address.IsUnc)
        {
            return Blocked();
        }

        return Local(address.LocalPath);
    }

    /// <summary>
    /// Resolves a relative address against the document's folder. A leading slash, which GitHub reads as the
    /// repository root, is read as the document's folder until vault and repository roots are known.
    /// </summary>
    /// <param name="text">The address as the HTML holds it.</param>
    /// <param name="location">The document's location.</param>
    /// <returns>The local file, or an unresolvable result when the document has no location.</returns>
    private static ResolvedAddress ResolveRelative(string text, DocumentLocation? location)
    {
        if (location is null)
        {
            return new ResolvedAddress { Kind = AddressKind.Unresolvable };
        }

        string relative = Uri.UnescapeDataString(PathPartOf(text));
        relative = relative.TrimStart('/', '\\');
        DocumentLocation document = location.Value;
        string? folder = Path.GetDirectoryName(document.Value);
        return Local(Path.Combine(folder ?? string.Empty, relative));
    }

    /// <summary>
    /// Gives the result for a local path, made full.
    /// </summary>
    /// <param name="path">The path, absolute or already combined with the document's folder.</param>
    /// <returns>The local file, or a blocked result for a path Windows cannot name.</returns>
    private static ResolvedAddress Local(string path)
    {
        try
        {
            string fullPath = Path.GetFullPath(path);
            return new ResolvedAddress { Kind = AddressKind.Local, Path = new FilePath(fullPath) };
        }
        catch (ArgumentException)
        {
            return Blocked();
        }
        catch (NotSupportedException)
        {
            return Blocked();
        }
        catch (PathTooLongException)
        {
            return Blocked();
        }
    }

    #endregion
}
