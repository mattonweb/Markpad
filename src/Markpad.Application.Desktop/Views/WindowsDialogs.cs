namespace Markpad.Application.Desktop.Views;

using System;
using Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Windows' own Open and Save dialogs, which show hidden folders (PRD OPEN-12), shown in place of Avalonia's on
/// Windows.
/// </summary>
internal sealed record WindowsDialogs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowsDialogs"/> class.
    /// </summary>
    /// <param name="open">The Open dialog, for documents and images.</param>
    /// <param name="save">The Save dialog, for Save As and the exports.</param>
    public WindowsDialogs(IOpenDialog open, ISaveDialog save)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(save);
        this.Open = open;
        this.Save = save;
    }

    /// <summary>
    /// Gets the Open dialog, for documents and images.
    /// </summary>
    public IOpenDialog Open { get; }

    /// <summary>
    /// Gets the Save dialog, for Save As and the exports.
    /// </summary>
    public ISaveDialog Save { get; }
}
