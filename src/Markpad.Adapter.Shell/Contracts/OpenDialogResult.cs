namespace Markpad.Adapter.Shell.Contracts;

/// <summary>
/// How the Open dialog ended: a file was chosen, it was cancelled, or it could not be shown, when the caller shows
/// another dialog instead.
/// </summary>
public sealed record OpenDialogResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OpenDialogResult"/> class.
    /// </summary>
    /// <param name="shown">Whether the dialog was shown.</param>
    /// <param name="file">The file chosen, if any.</param>
    private OpenDialogResult(bool shown, ChosenFile? file)
    {
        this.Shown = shown;
        this.File = file;
    }

    /// <summary>
    /// Gets the result of a dialog that could not be shown.
    /// </summary>
    public static OpenDialogResult Unavailable { get; } = new OpenDialogResult(shown: false, file: null);

    /// <summary>
    /// Gets the result of a dialog closed without a file.
    /// </summary>
    public static OpenDialogResult Cancelled { get; } = new OpenDialogResult(shown: true, file: null);

    /// <summary>
    /// Gets a value indicating whether the dialog was shown.
    /// </summary>
    public bool Shown { get; }

    /// <summary>
    /// Gets the file chosen, or <see langword="null"/> when none was.
    /// </summary>
    public ChosenFile? File { get; }

    /// <summary>
    /// Gets the result of a dialog in which a file was chosen.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The result.</returns>
    public static OpenDialogResult Chose(ChosenFile file)
    {
        return new OpenDialogResult(shown: true, file);
    }
}
