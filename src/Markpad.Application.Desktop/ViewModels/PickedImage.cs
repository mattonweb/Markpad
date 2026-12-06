namespace Markpad.Application.Desktop.ViewModels;

/// <summary>
/// An image file the user chose to insert, as the Image button's dialog read it.
/// </summary>
internal sealed record PickedImage
{
    /// <summary>
    /// Gets the file's name, which the saved copy keeps.
    /// </summary>
    required public string FileName { get; init; }

    /// <summary>
    /// Gets the file's bytes.
    /// </summary>
    required public byte[] Content { get; init; }
}
