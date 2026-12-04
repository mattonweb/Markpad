namespace Markpad.Test.Unit;

using System;
using System.IO;
using System.Linq;

/// <summary>
/// Reads the fixture files copied beside the test assembly from the <c>Fixtures</c> folder.
/// </summary>
internal static class FixtureFiles
{
    #region Public Methods

    /// <summary>
    /// Reads a fixture as text with every line ending as a line feed, the form a document session holds. Git may check
    /// fixtures out with carriage returns, which would shift every source offset.
    /// </summary>
    /// <param name="folder">The fixture folder, such as <c>Rendering</c>.</param>
    /// <param name="fileName">The file name.</param>
    /// <returns>The text.</returns>
    public static string ReadText(string folder, string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", folder, fileName);
        string text = File.ReadAllText(path);
        return text.Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>
    /// Lists the fixtures in a folder.
    /// </summary>
    /// <param name="folder">The fixture folder.</param>
    /// <param name="searchPattern">The file pattern, such as <c>*.md</c>.</param>
    /// <returns>The file names, without their folder.</returns>
    public static string[] List(string folder, string searchPattern)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", folder);
        string[] paths = Directory.GetFiles(path, searchPattern);
        return paths.Select(static path => Path.GetFileName(path)).ToArray();
    }

    #endregion
}
