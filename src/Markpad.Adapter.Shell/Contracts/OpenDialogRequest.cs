namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.Collections.Generic;

/// <summary>
/// What an Open dialog shows: its title, the file types it offers, the first one chosen, and the folder it opens in.
/// </summary>
public sealed record OpenDialogRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OpenDialogRequest"/> class.
    /// </summary>
    /// <param name="title">The dialog's title, such as "Open".</param>
    /// <param name="types">The file types offered, the first chosen when the dialog opens.</param>
    /// <exception cref="ArgumentException">The title is empty, or no file type is offered.</exception>
    public OpenDialogRequest(string title, IReadOnlyList<DialogFileType> types)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(types);
        if (types.Count == 0)
        {
            throw new ArgumentException("An Open dialog offers at least one file type.", nameof(types));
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
    /// Gets the folder the dialog opens in, or <see langword="null"/> for the one Windows remembers.
    /// </summary>
    public string? Folder { get; init; }
}
