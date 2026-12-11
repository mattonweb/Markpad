namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Reads the note a link points to, for its preview: from the tab that holds it, so the preview shows what the user
/// sees there, or else from disk. A note longer than a note embed shows is not read for a preview either.
/// </summary>
internal sealed class NoteReader : INoteReader
{
    /// <summary>
    /// The most characters a preview shows: about 1 MB of text, as for a note embed.
    /// </summary>
    public const int MostCharacters = 1024 * 1024;

    #region Private Fields

    /// <summary>
    /// Holds the open tabs.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// Reads a note that no tab holds.
    /// </summary>
    private readonly IDocumentStore _documents;

    #endregion Private Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="NoteReader"/> class.
    /// </summary>
    /// <param name="workspace">Holds the open tabs.</param>
    /// <param name="documents">Reads a note that no tab holds.</param>
    public NoteReader(IWorkspace workspace, IDocumentStore documents)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(documents);
        this._workspace = workspace;
        this._documents = documents;
    }

    #endregion Constructors

    #region Public Methods

    /// <inheritdoc/>
    public async Task<SessionText?> ReadAsync(DocumentPath path, CancellationToken cancellationToken = default)
    {
        SessionText? text = this.OpenText(path);
        if (text is null)
        {
            ReadOutcome read = await this._documents.ReadAsync(path, cancellationToken).ConfigureAwait(false);
            text = read.Document?.Text;
        }

        return text is { } found && found.Value.Length <= MostCharacters ? found : null;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Finds the text of the tab that holds a note, when its text is loaded.
    /// </summary>
    /// <param name="path">The note's path.</param>
    /// <returns>The text, or <see langword="null"/> when no tab holds it.</returns>
    private SessionText? OpenText(DocumentPath path)
    {
        return this._workspace.Tabs
            .FirstOrDefault(tab => string.Equals(tab.Path?.Value, path.Value, StringComparison.OrdinalIgnoreCase))
            ?.Text;
    }

    #endregion Private Methods
}
