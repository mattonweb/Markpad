namespace Markpad.Test.Integration;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// A real folder under the system's temporary folder, created empty for one test and deleted after it.
/// </summary>
internal sealed class TemporaryFolder : IDisposable
{
    #region Private Fields

    /// <summary>
    /// The junctions created inside the folder, deleted on their own before the folder: a recursive delete takes a
    /// junction for a volume mount point and fails to unmount it.
    /// </summary>
    private readonly List<string> _junctions = [];

    #endregion Private Fields

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TemporaryFolder"/> class and creates the folder.
    /// </summary>
    public TemporaryFolder()
    {
        string name = "markpad-integration-" + Guid.NewGuid().ToString("N");
        this.Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), name);
        Directory.CreateDirectory(this.Path);
    }

    #endregion Public Constructors

    #region Properties

    /// <summary>
    /// Gets the folder's full path.
    /// </summary>
    public string Path { get; }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Creates a directory junction, which Windows lets any user create, unlike a symbolic link.
    /// </summary>
    /// <param name="link">The junction's full path, inside this folder.</param>
    /// <param name="target">The folder it points at.</param>
    public void CreateJunction(string link, string target)
    {
        this._junctions.Add(link);
        ProcessStartInfo start = new ProcessStartInfo("cmd.exe")
        {
            ArgumentList = { "/c", "mklink", "/J", link, target },
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        using (Process process = Process.Start(start) ?? throw new InvalidOperationException("cmd.exe did not start."))
        {
            process.WaitForExit();
            Assert.AreEqual(
                0,
                process.ExitCode,
                "mklink /J should create the junction.");
        }
    }

    /// <summary>
    /// Combines the folder's path with a relative path.
    /// </summary>
    /// <param name="relative">The relative path.</param>
    /// <returns>The full path.</returns>
    public string Combine(string relative)
    {
        return System.IO.Path.Combine(this.Path, relative);
    }

    /// <summary>
    /// Deletes the folder: its junctions first, then read-only marks, then everything.
    /// </summary>
    public void Dispose()
    {
        DirectoryInfo root = new DirectoryInfo(this.Path);
        if (!root.Exists)
        {
            return;
        }

        foreach (string junction in this._junctions)
        {
            Directory.Delete(junction);
        }

        foreach (FileInfo file in root.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            file.IsReadOnly = false;
        }

        root.Delete(recursive: true);
    }

    #endregion Public Methods
}
