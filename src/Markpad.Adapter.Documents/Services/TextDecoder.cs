namespace Markpad.Adapter.Documents.Services;

using System;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Entities;

/// <summary>
/// Decodes a file's bytes to text, deciding the encoding the way PRD OPEN-8 says: a byte-order mark, then strict
/// UTF-8, then the system's ANSI code page. Refuses bytes that are not text (PRD OPEN-11).
/// </summary>
internal sealed class TextDecoder
{
    /// <summary>
    /// How many bytes from the start are checked for zero bytes before decoding (docs/SDD.md section 5.1).
    /// </summary>
    private const int InspectedBytes = 8192;

    /// <summary>
    /// The share of a file's zero bytes that must fall on one side of each byte pair for it to be read as UTF-16
    /// without a byte-order mark: text that is mostly ASCII puts every zero on the same side.
    /// </summary>
    private const double Utf16ZeroShare = 0.9;

    /// <summary>
    /// The share of the inspected bytes that must be zero for a file to be read as UTF-16 without a byte-order mark:
    /// text that is mostly ASCII has a zero in nearly every byte pair, where a stray zero in other text has one.
    /// </summary>
    private const double Utf16ZeroDensity = 0.25;

    #region Private Fields

    /// <summary>
    /// The adapter's options, which name the fallback code page.
    /// </summary>
    private readonly DocumentsOptions _options;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TextDecoder"/> class.
    /// </summary>
    /// <param name="options">The adapter's options, which name the fallback code page.</param>
    public TextDecoder(DocumentsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._options = options;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Decodes a file's bytes.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="chosen">The encoding the user chose, or <see langword="null"/> to detect it.</param>
    /// <returns>The text, or <see langword="null"/> when the bytes are not text.</returns>
    public DecodedText? Decode(byte[] bytes, CodePage? chosen)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        DecodedText? decoded = chosen is CodePage encoding ? DecodeChosen(bytes, encoding) : this.Detect(bytes);
        return decoded is null || decoded.Raw.Contains('\0', StringComparison.Ordinal) ? null : decoded;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Finds the encoding a byte-order mark names.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The encoding, or <see langword="null"/> when the file has no mark.</returns>
    private static CodePage? MarkedEncoding(byte[] bytes)
    {
        CodePage[] marked = [CodePage.Utf8, CodePage.Utf16LittleEndian, CodePage.Utf16BigEndian];
        return marked
            .Where(codePage => bytes.AsSpan().StartsWith(TextEncodings.Preamble(codePage)))
            .Select(static codePage => (CodePage?)codePage)
            .FirstOrDefault();
    }

    /// <summary>
    /// Finds the byte order of UTF-16 text without a byte-order mark from where its zero bytes fall.
    /// </summary>
    /// <param name="bytes">The file's bytes, which hold at least one zero byte.</param>
    /// <returns>The encoding, or <see langword="null"/> when the zero bytes do not follow UTF-16's pattern.</returns>
    private static CodePage? Utf16Order(byte[] bytes)
    {
        int inspected = Math.Min(bytes.Length, InspectedBytes);
        int[] zeros = Enumerable.Range(0, inspected).Where(index => bytes[index] == 0).ToArray();
        int odd = zeros.Count(static index => index % 2 == 1);
        int even = zeros.Length - odd;
        bool paired = bytes.Length % 2 == 0 && zeros.Length >= inspected * Utf16ZeroDensity;
        double sided = zeros.Length * Utf16ZeroShare;
        return (paired, odd >= sided, even >= sided) switch
        {
            (false, _, _) =>
                null,
            (_, true, _) =>
                CodePage.Utf16LittleEndian,
            (_, _, true) =>
                CodePage.Utf16BigEndian,
            _ =>
                null,
        };
    }

    /// <summary>
    /// Decodes bytes in an encoding, strictly when they are valid in it and with replacements when they are not.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="codePage">The encoding.</param>
    /// <param name="start">How many bytes of byte-order mark to skip.</param>
    /// <returns>The text, marked lossy when the bytes were not valid.</returns>
    private static DecodedText Decode(byte[] bytes, CodePage codePage, int start)
    {
        string? strict = TryDecode(TextEncodings.Strict(codePage), bytes, start);
        return new DecodedText
        {
            Raw = strict ?? TextEncodings.Lenient(codePage).GetString(bytes, start, bytes.Length - start),
            Encoding = codePage,
            ByteOrderMark = start > 0,
            Lossy = strict is null,
        };
    }

    /// <summary>
    /// Decodes bytes in the encoding the user chose, skipping its byte-order mark when they start with it.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="codePage">The encoding.</param>
    /// <returns>The text, marked lossy when the bytes were not valid in the encoding.</returns>
    private static DecodedText DecodeChosen(byte[] bytes, CodePage codePage)
    {
        byte[] mark = TextEncodings.Preamble(codePage);
        return Decode(bytes, codePage, bytes.AsSpan().StartsWith(mark) ? mark.Length : 0);
    }

    /// <summary>
    /// Decodes bytes with an encoding that throws on invalid input.
    /// </summary>
    /// <param name="encoding">The strict encoding.</param>
    /// <param name="bytes">The bytes.</param>
    /// <param name="start">How many bytes to skip.</param>
    /// <returns>The text, or <see langword="null"/> when the bytes are not valid in the encoding.</returns>
    private static string? TryDecode(Encoding encoding, byte[] bytes, int start)
    {
        try
        {
            return encoding.GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>
    /// Decodes a file's bytes in the encoding they suggest: its byte-order mark's, or else the one its content fits.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The text, or <see langword="null"/> when the bytes are not text.</returns>
    private DecodedText? Detect(byte[] bytes)
    {
        return MarkedEncoding(bytes) is CodePage marked
            ? Decode(bytes, marked, TextEncodings.Preamble(marked).Length)
            : this.DecodeUnmarked(bytes);
    }

    /// <summary>
    /// Decodes a file without a byte-order mark: as UTF-16 when its zero bytes say so, as UTF-8 when it is valid
    /// UTF-8, and otherwise in the fallback code page, marked lossy unless encoding it again gives the same bytes.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The text, or <see langword="null"/> when bytes that look like UTF-16 are not valid UTF-16.</returns>
    private DecodedText? DecodeUnmarked(byte[] bytes)
    {
        bool hasZeros = bytes.AsSpan(0, Math.Min(bytes.Length, InspectedBytes)).Contains((byte)0);
        CodePage? utf16 = hasZeros ? Utf16Order(bytes) : null;
        if (utf16 is not null)
        {
            DecodedText wide = Decode(bytes, utf16.Value, 0);
            return wide.Lossy ? null : wide;
        }

        string? utf8 = TryDecode(TextEncodings.Strict(CodePage.Utf8), bytes, 0);
        return utf8 is null
            ? this.DecodeFallback(bytes)
            : new DecodedText { Raw = utf8, Encoding = CodePage.Utf8, ByteOrderMark = false, Lossy = false };
    }

    /// <summary>
    /// Decodes bytes in the fallback code page.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The text, marked lossy unless encoding it again gives the same bytes.</returns>
    private DecodedText DecodeFallback(byte[] bytes)
    {
        CodePage codePage = this._options.FallbackCodePage;
        Encoding encoding = TextEncodings.Lenient(codePage);
        string raw = encoding.GetString(bytes);
        return new DecodedText
        {
            Raw = raw,
            Encoding = codePage,
            ByteOrderMark = false,
            Lossy = !encoding.GetBytes(raw).AsSpan().SequenceEqual(bytes),
        };
    }

    #endregion
}
