namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Takes files dropped on the window's own controls: the start screen, the title bar, the tab strip, the bars and the
/// outline (PRD OPEN-5). The document page is a native window of its own, which Avalonia sees no drop on; its script
/// takes those.
/// </summary>
internal sealed class FileDrops
{
    /// <summary>
    /// Opens the dropped files.
    /// </summary>
    private readonly Func<IReadOnlyList<DocumentPath>, Task> _open;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FileDrops"/> class.
    /// </summary>
    /// <param name="open">Opens the dropped files.</param>
    private FileDrops(Func<IReadOnlyList<DocumentPath>, Task> open)
    {
        this._open = open;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Opens the files dropped on a window from now on.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="open">Opens the dropped files.</param>
    public static void Attach(Window window, Func<IReadOnlyList<DocumentPath>, Task> open)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(open);
        FileDrops drops = new FileDrops(open);
        DragDrop.SetAllowDrop(window, true);
        window.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        window.AddHandler(DragDrop.DropEvent, drops.OnDrop);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Shows that files can be dropped, as a copy, which leaves them where they are; nothing else can.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The drag.</param>
    private static void OnDragOver(object? sender, DragEventArgs e)
    {
        bool files = e.DataTransfer.Contains(DataFormat.File);
        e.DragEffects = files ? e.DragEffects & DragDropEffects.Copy : DragDropEffects.None;
    }

    /// <summary>
    /// Opens the dropped files that are on a disk, rather than, say, in an email.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The drop.</param>
    private void OnDrop(object? sender, DragEventArgs e)
    {
        IStorageItem[] items = e.DataTransfer.TryGetFiles() ?? [];
        DocumentPath[] files = items
            .Select(static item => item.TryGetLocalPath())
            .OfType<string>()
            .Select(static path => new DocumentPath(path))
            .ToArray();
        _ = this._open(files);
    }

    #endregion Private Methods
}
