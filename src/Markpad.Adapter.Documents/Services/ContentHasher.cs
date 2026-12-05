namespace Markpad.Adapter.Documents.Services;

using System;
using System.Security.Cryptography;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Hashes a file's bytes.
/// </summary>
internal static class ContentHasher
{
    /// <summary>
    /// Hashes bytes with SHA-256.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The hash.</returns>
    public static ContentHash Hash(ReadOnlySpan<byte> bytes)
    {
        return new ContentHash(Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }
}
