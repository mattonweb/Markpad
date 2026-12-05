namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.IO;

/// <summary>
/// The file name an attachment is saved under, such as <c>Pasted image 20261205141500.png</c>: one name, with no
/// folder (docs/SDD.md section 5.4).
/// </summary>
public readonly record struct AttachmentName
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentName"/> class.
    /// </summary>
    /// <param name="value">The file name.</param>
    /// <exception cref="ArgumentException">The value is empty, names a folder, or holds a character a file name
    /// cannot.</exception>
    public AttachmentName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || value.Trim('.').Length == 0)
        {
            throw new ArgumentException("The value must be a file name, with no folder.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the file name.
    /// </summary>
    public string Value { get; }
}
