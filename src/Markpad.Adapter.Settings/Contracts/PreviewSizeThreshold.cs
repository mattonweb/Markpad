namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The longest Markdown text Live Preview shows, in characters; a longer one shows as Source (PRD QUAL-2): the
/// <c>previewSizeThreshold</c> setting. It counts characters of the tab's text, not bytes on disk, as milestone 6
/// built it (docs/SDD.md section 12.6).
/// </summary>
public readonly record struct PreviewSizeThreshold
{
    /// <summary>
    /// The smallest threshold accepted.
    /// </summary>
    public const int Smallest = 10_000;

    /// <summary>
    /// The largest threshold accepted: the 10 MB file limit, which no text can pass.
    /// </summary>
    public const int Largest = 10_485_760;

    /// <summary>
    /// The default: about 1 MB.
    /// </summary>
    public static readonly PreviewSizeThreshold Default = new PreviewSizeThreshold(1_000_000);

    /// <summary>
    /// Initializes a new instance of the <see cref="PreviewSizeThreshold"/> class.
    /// </summary>
    /// <param name="characters">The threshold, from <see cref="Smallest"/> to <see cref="Largest"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The threshold is outside that range.</exception>
    public PreviewSizeThreshold(int characters)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(characters, Smallest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(characters, Largest);
        this.Characters = characters;
    }

    /// <summary>
    /// Gets the threshold in characters.
    /// </summary>
    public int Characters { get; }
}
