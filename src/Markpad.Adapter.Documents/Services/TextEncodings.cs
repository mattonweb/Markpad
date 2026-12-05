namespace Markpad.Adapter.Documents.Services;

using System;
using System.Text;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Finds the .NET encoding for a code page, in a strict form that refuses invalid input and a lenient form that
/// replaces it.
/// </summary>
internal static class TextEncodings
{
    /// <summary>
    /// UTF-8 that refuses invalid bytes and unpaired surrogates.
    /// </summary>
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    /// <summary>
    /// UTF-16 little-endian that refuses invalid input.
    /// </summary>
    private static readonly UnicodeEncoding StrictUtf16LittleEndian = new UnicodeEncoding(
        bigEndian: false,
        byteOrderMark: false,
        throwOnInvalidBytes: true);

    /// <summary>
    /// UTF-16 big-endian that refuses invalid input.
    /// </summary>
    private static readonly UnicodeEncoding StrictUtf16BigEndian = new UnicodeEncoding(
        bigEndian: true,
        byteOrderMark: false,
        throwOnInvalidBytes: true);

    #region Public Methods

    /// <summary>
    /// Gets an encoding that throws on any byte or character it cannot convert.
    /// </summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>The encoding.</returns>
    public static Encoding Strict(CodePage codePage)
    {
        return codePage.Value switch
        {
            65001 =>
                StrictUtf8,
            1200 =>
                StrictUtf16LittleEndian,
            1201 =>
                StrictUtf16BigEndian,
            _ =>
                FromProvider(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
        };
    }

    /// <summary>
    /// Gets an encoding that replaces what it cannot convert, for showing a file that is not valid in its encoding.
    /// </summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>The encoding.</returns>
    public static Encoding Lenient(CodePage codePage)
    {
        return codePage.Value switch
        {
            65001 =>
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            1200 =>
                new UnicodeEncoding(bigEndian: false, byteOrderMark: false),
            1201 =>
                new UnicodeEncoding(bigEndian: true, byteOrderMark: false),
            _ =>
                FromProvider(codePage, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback),
        };
    }

    /// <summary>
    /// Gets the byte-order mark a file in the code page starts with when it has one.
    /// </summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>The mark's bytes; empty for a code page that has none.</returns>
    public static byte[] Preamble(CodePage codePage)
    {
        return codePage.Value switch
        {
            65001 =>
                [0xEF, 0xBB, 0xBF],
            1200 =>
                [0xFF, 0xFE],
            1201 =>
                [0xFE, 0xFF],
            _ =>
                [],
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets a Windows code page from the code-pages provider, which .NET does not load by default.
    /// </summary>
    /// <param name="codePage">The code page.</param>
    /// <param name="encoderFallback">What encoding does with a character the code page lacks.</param>
    /// <param name="decoderFallback">What decoding does with a byte the code page does not define.</param>
    /// <returns>The encoding.</returns>
    private static Encoding FromProvider(
        CodePage codePage,
        EncoderFallback encoderFallback,
        DecoderFallback decoderFallback)
    {
        Encoding? encoding = CodePagesEncodingProvider.Instance
            .GetEncoding(codePage.Value, encoderFallback, decoderFallback);
        return encoding ?? Encoding.GetEncoding(codePage.Value, encoderFallback, decoderFallback);
    }

    #endregion
}
