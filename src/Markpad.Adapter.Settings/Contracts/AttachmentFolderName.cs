namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.IO;
using System.Linq;

/// <summary>
/// The folder, relative to a document's own folder, that pasted and dropped images go in outside an Obsidian vault:
/// the <c>attachmentFolder</c> setting (PRD IMG-9). It may hold subfolders, as <c>media/images</c>, but never leaves
/// the document's folder.
/// </summary>
public readonly record struct AttachmentFolderName
{
    /// <summary>
    /// The default: an <c>assets</c> folder beside the document.
    /// </summary>
    public static readonly AttachmentFolderName Default = new AttachmentFolderName("assets");

    /// <summary>
    /// The longest name accepted.
    /// </summary>
    private const int MostCharacters = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentFolderName"/> class.
    /// </summary>
    /// <param name="value">The relative folder, with <c>/</c> or <c>\</c> between its parts.</param>
    /// <exception cref="ArgumentException">
    /// The name is empty, too long, rooted, or has a part that is empty, <c>.</c>, <c>..</c>, ends in a period or a
    /// space, or holds a character Windows refuses in a file name.
    /// </exception>
    public AttachmentFolderName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        string[] parts = value.Replace('\\', '/').Split('/');
        if (value.Length > MostCharacters || Path.IsPathRooted(value) || !parts.All(IsFolderPart))
        {
            throw new ArgumentException(
                "The folder must be a relative path inside the document's folder.",
                nameof(value));
        }

        this.Value = string.Join(Path.DirectorySeparatorChar, parts);
    }

    /// <summary>
    /// Gets the relative folder, with the system's separator between its parts.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets whether one part of the path can name a folder inside the document's folder.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool IsFolderPart(string part)
    {
        return part.Length > 0
            && part != "."
            && part != ".."
            && !part.EndsWith('.')
            && !part.EndsWith(' ')
            && part.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }
}
