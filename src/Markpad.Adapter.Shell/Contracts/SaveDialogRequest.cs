namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.Collections.Generic;

/// <summary>
/// What a Save dialog shows: its title, the file types it offers, the first one chosen, and the name and folder it
/// suggests.
/// </summary>
public sealed record SaveDialogRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SaveDialogRequest"/> class.
    /// </summary>
    /// <param name="title">The dialog's title, such as "Save As".</param>
    /// <param name="types">The file types offered, the first chosen when the dialog opens.</param>
    /// <exception cref="ArgumentException">The title is empty, or no file type is offered.</exception>
    public SaveDialogRequest(string title, IReadOnlyList<DialogFileType> types)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(types);
        if (types.Count == 0)
        {
            throw new ArgumentException("A Save dialog offers at least one file type.", nameof(types));
        }

        this.Title = title;
        this.Types = types;
    }

    /// <summary>
    /// Gets the dialog's title.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the file types offered, the first chosen when the dialog opens.
    /// </summary>
    public IReadOnlyList<DialogFileType> Types { get; }

    /// <summary>
    /// Gets the file's name the dialog suggests, or an empty string for none.
    /// </summary>
    public string SuggestedName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the folder the dialog opens in, or <see langword="null"/> for the one Windows remembers.
    /// </summary>
    public string? Folder { get; init; }

    /// <summary>
    /// Gets the extension, without its period, added to a name typed without one, such as <c>md</c>.
    /// </summary>
    public string DefaultExtension { get; init; } = string.Empty;
}
