namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// One card in the start screen's recent files: the file's name, and its full path, which the card trims from the
/// start (PRD OPEN-5).
/// </summary>
internal sealed class RecentFileViewModel
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RecentFileViewModel"/> class.
    /// </summary>
    /// <param name="path">The file.</param>
    public RecentFileViewModel(DocumentPath path)
    {
        this.Path = path;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the file.
    /// </summary>
    public DocumentPath Path { get; }

    /// <summary>
    /// Gets the file's name.
    /// </summary>
    public string Name => System.IO.Path.GetFileName(this.Path.Value);

    /// <summary>
    /// Gets the file's full path.
    /// </summary>
    public string Location => this.Path.Value;

    #endregion Properties
}
