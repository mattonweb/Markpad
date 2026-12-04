namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Recognizes an image format from a file's first bytes, never from its extension, so a file that is not an image is
/// never served as one (PRD IMG-3, IMG-7).
/// </summary>
internal static class ImageSignature
{
    #region Public Fields

    /// <summary>
    /// How many leading bytes recognition reads. SVG needs the most, to find its root element after a declaration.
    /// </summary>
    public const int Length = 512;

    #endregion

    #region Private Fields

    /// <summary>
    /// The PNG signature.
    /// </summary>
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// The JPEG signature.
    /// </summary>
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];

    /// <summary>
    /// The ICO signature.
    /// </summary>
    private static readonly byte[] Icon = [0x00, 0x00, 0x01, 0x00];

    #endregion

    #region Public Methods

    /// <summary>
    /// Recognizes an image format.
    /// </summary>
    /// <param name="head">Up to <see cref="Length"/> bytes from the start of the file.</param>
    /// <returns>The content type, or <see langword="null"/> when the bytes are not a known image format.</returns>
    public static MediaType? Detect(ReadOnlySpan<byte> head)
    {
        string? type = DetectBinary(head) ?? DetectSvg(head);
        return type is null ? null : new MediaType(type);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Recognizes the binary image formats.
    /// </summary>
    /// <param name="head">The file's first bytes.</param>
    /// <returns>The content type, or <see langword="null"/>.</returns>
    private static string? DetectBinary(ReadOnlySpan<byte> head)
    {
        return head switch
        {
            _ when head.StartsWith(Png) =>
                "image/png",
            _ when head.StartsWith(Jpeg) =>
                "image/jpeg",
            _ when StartsWithText(head, 0, "GIF87a") || StartsWithText(head, 0, "GIF89a") =>
                "image/gif",
            _ when StartsWithText(head, 0, "RIFF") && StartsWithText(head, 8, "WEBP") =>
                "image/webp",
            _ when StartsWithText(head, 4, "ftypavif") || StartsWithText(head, 4, "ftypavis") =>
                "image/avif",
            _ when StartsWithText(head, 0, "BM") =>
                "image/bmp",
            _ when head.StartsWith(Icon) =>
                "image/x-icon",
            _ =>
                null,
        };
    }

    /// <summary>
    /// Recognizes SVG: text whose first bytes hold an <c>&lt;svg</c> element.
    /// </summary>
    /// <param name="head">The file's first bytes.</param>
    /// <returns>The SVG content type, or <see langword="null"/>.</returns>
    private static string? DetectSvg(ReadOnlySpan<byte> head)
    {
        string text = Encoding.UTF8.GetString(head);
        string start = text.TrimStart('﻿', ' ', '\t', '\r', '\n');
        bool looksLikeMarkup = start.StartsWith('<');
        bool hasSvgElement = text.Contains("<svg", StringComparison.OrdinalIgnoreCase);
        return looksLikeMarkup && hasSvgElement ? "image/svg+xml" : null;
    }

    /// <summary>
    /// Tells whether bytes at an offset spell an ASCII text.
    /// </summary>
    /// <param name="head">The file's first bytes.</param>
    /// <param name="offset">Where the text should start.</param>
    /// <param name="text">The ASCII text.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool StartsWithText(ReadOnlySpan<byte> head, int offset, string text)
    {
        if (head.Length < offset + text.Length)
        {
            return false;
        }

        return head.Slice(offset).StartsWith(Encoding.ASCII.GetBytes(text));
    }

    #endregion
}
