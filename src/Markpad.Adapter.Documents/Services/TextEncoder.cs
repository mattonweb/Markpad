namespace Markpad.Adapter.Documents.Services;

using System;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Encodes session text back into a file's bytes in the format it was read in (PRD SAVE-2).
/// </summary>
internal static class TextEncoder
{
    #region Public Methods

    /// <summary>
    /// Encodes text with its line endings, encoding and byte-order mark.
    /// </summary>
    /// <param name="text">The session text.</param>
    /// <param name="format">The format to write.</param>
    /// <returns>The bytes, or <see langword="null"/> when the text holds a character the encoding cannot represent.
    /// </returns>
    public static byte[]? Encode(SessionText text, TextFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);
        string raw = LineEndingCodec.Join(new DocumentText { Text = text, LineEndings = format.LineEndings });
        byte[]? body = TryEncode(TextEncodings.Strict(format.Encoding), raw);
        byte[] preamble = format.ByteOrderMark ? TextEncodings.Preamble(format.Encoding) : [];
        return body is null ? null : preamble.Concat(body).ToArray();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Encodes text with an encoding that throws on a character it cannot represent.
    /// </summary>
    /// <param name="encoding">The strict encoding.</param>
    /// <param name="raw">The text.</param>
    /// <returns>The bytes, or <see langword="null"/> when a character cannot be represented.</returns>
    private static byte[]? TryEncode(Encoding encoding, string raw)
    {
        try
        {
            return encoding.GetBytes(raw);
        }
        catch (EncoderFallbackException)
        {
            return null;
        }
    }

    #endregion
}
