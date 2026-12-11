namespace Markpad.Adapter.Shell.Services;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Windows' <c>COMDLG_FILTERSPEC</c>: one file type a dialog offers, its name and its patterns.
/// </summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal readonly record struct FileTypeFilter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileTypeFilter"/> class.
    /// </summary>
    /// <param name="name">The name the dialog shows, such as "Markdown".</param>
    /// <param name="patterns">The patterns, separated by semicolons, such as <c>*.md;*.markdown</c>.</param>
    public FileTypeFilter(string name, string patterns)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(patterns);
        this.Name = name;
        this.Patterns = patterns;
    }

    /// <summary>
    /// Gets the name the dialog shows.
    /// </summary>
    [field: MarshalAs(UnmanagedType.LPWStr)]
    public string Name { get; }

    /// <summary>
    /// Gets the patterns, separated by semicolons.
    /// </summary>
    [field: MarshalAs(UnmanagedType.LPWStr)]
    public string Patterns { get; }
}
