namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.Threading.Tasks;

/// <summary>
/// Watches open files for changes made by other programs (PRD SAVE-5, SAVE-6, SAVE-8).
/// </summary>
public interface IDocumentWatcher
{
    /// <summary>
    /// Starts watching a file. Changes within 500 ms of each other are reported once, after the file has been quiet,
    /// on a thread-pool thread. A file that cannot be read at that moment, such as one another program still has
    /// locked, is not reported; the write that releases it raises another change.
    /// </summary>
    /// <param name="path">The file's real path, as <see cref="LoadedDocument.RealPath"/> gives it.</param>
    /// <param name="onChange">Called with each change.</param>
    /// <returns>An object that stops watching when disposed.</returns>
    IDisposable Watch(DocumentPath path, Func<DiskChange, Task> onChange);
}
