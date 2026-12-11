namespace Markpad.Adapter.Shell.Contracts;

/// <summary>
/// How a Save dialog ended: a file and type were chosen, it was cancelled, or it could not be shown, when the caller
/// shows another dialog instead.
/// </summary>
public sealed record SaveDialogResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SaveDialogResult"/> class.
    /// </summary>
    /// <param name="shown">Whether the dialog was shown.</param>
    /// <param name="file">The file chosen, if any.</param>
    /// <param name="type">The file type chosen with it, if any.</param>
    private SaveDialogResult(bool shown, ChosenFile? file, DialogFileType? type)
    {
        this.Shown = shown;
        this.File = file;
        this.Type = type;
    }

    /// <summary>
    /// Gets the result of a dialog that could not be shown.
    /// </summary>
    public static SaveDialogResult Unavailable { get; } = new SaveDialogResult(shown: false, file: null, type: null);

    /// <summary>
    /// Gets the result of a dialog closed without a file.
    /// </summary>
    public static SaveDialogResult Cancelled { get; } = new SaveDialogResult(shown: true, file: null, type: null);

    /// <summary>
    /// Gets a value indicating whether the dialog was shown.
    /// </summary>
    public bool Shown { get; }

    /// <summary>
    /// Gets the file chosen, or <see langword="null"/> when none was.
    /// </summary>
    public ChosenFile? File { get; }

    /// <summary>
    /// Gets the file type chosen with the file, or <see langword="null"/> when no file was.
    /// </summary>
    public DialogFileType? Type { get; }

    /// <summary>
    /// Gets the result of a dialog in which a file was chosen.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="type">The file type chosen with it.</param>
    /// <returns>The result.</returns>
    public static SaveDialogResult Chose(ChosenFile file, DialogFileType type)
    {
        return new SaveDialogResult(shown: true, file, type);
    }
}
