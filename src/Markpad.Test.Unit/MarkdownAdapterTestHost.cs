namespace Markpad.Test.Unit;

using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds the Markdown adapter the way the application registers it, over a fake file system, and holds the values
/// the adapter's tests share.
/// </summary>
internal static class MarkdownAdapterTestHost
{
    #region Public Fields

    /// <summary>
    /// The invented document every test renders as, in an invented garden-notes folder.
    /// </summary>
    public static readonly DocumentLocation Location = new DocumentLocation(@"C:\garden\notes\plan.md");

    /// <summary>
    /// The options the application passes: remote images on, local images under <c>https://resource.markpad/</c>.
    /// </summary>
    public static readonly RenderOptions Options = new RenderOptions
    {
        AllowRemoteImages = true,
        ImageBaseAddress = new Uri("https://resource.markpad/"),
    };

    /// <summary>
    /// The last-write time every fake file starts with, so tokens are the same on every run.
    /// </summary>
    public static readonly DateTime FileTime = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// The first bytes of a PNG file, which is all the image reader checks.
    /// </summary>
    public static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    #endregion

    #region Public Methods

    /// <summary>
    /// Creates a fake file system holding the given files, each written at <see cref="FileTime"/>.
    /// </summary>
    /// <param name="files">Each file's full path and bytes.</param>
    /// <returns>The file system.</returns>
    public static MockFileSystem CreateFileSystem(IDictionary<string, byte[]> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        MockFileSystem fileSystem = new MockFileSystem();
        foreach (KeyValuePair<string, byte[]> file in files)
        {
            fileSystem.AddFile(file.Key, new MockFileData(file.Value));
            fileSystem.File.SetLastWriteTimeUtc(file.Key, FileTime);
        }

        return fileSystem;
    }

    /// <summary>
    /// Creates a fake file system holding an invented Obsidian vault at <c>C:\garden</c>, around the document every
    /// test renders as: the images the fixtures show, and the notes their wikilinks and embeds name.
    /// </summary>
    /// <returns>The file system.</returns>
    public static MockFileSystem CreateGarden()
    {
        return CreateFileSystem(new Dictionary<string, byte[]>
        {
            [@"C:\garden\.obsidian\app.json"] = Text("{ \"attachmentFolderPath\": \"attachments\" }"),
            [@"C:\garden\notes\images\raised-bed.png"] = PngBytes,
            [@"C:\garden\notes\images\plan.png"] = PngBytes,
            [@"C:\garden\notes\guide.md"] = Text("# Guide"),
            [@"C:\garden\notes\Seed list.md"] = Text(
                "---\nseason: spring\n---\n# Seed list\n\nSow indoors in March.\n\n## Tomatoes\n\n" +
                "Start them warm, then [feed](../Compost.md) them.\n\nHarden off before planting. ^harden\n\n" +
                "## Squash\n\nSow direct in May.\n"),
            [@"C:\garden\notes\Loop.md"] = Text("A note that embeds itself:\n\n![[Loop]]\n"),
            [@"C:\garden\notes\Level one.md"] = Text("Level one.\n\n![[Level two]]\n"),
            [@"C:\garden\notes\Level two.md"] = Text("Level two.\n\n![[Level three]]\n"),
            [@"C:\garden\notes\Level three.md"] = Text("Level three.\n\n![[Level four]]\n"),
            [@"C:\garden\notes\Level four.md"] = Text("Level four.\n"),
            [@"C:\garden\notes\old\Compost.md"] = Text("# Old compost notes"),
            [@"C:\garden\Compost.md"] = Text("# Compost"),
            [@"C:\garden\.templates\Weekly.md"] = Text("# Weekly"),
            [@"C:\garden\node_modules\Skipped.md"] = Text("# Skipped"),
            [@"C:\garden\journal\Frost dates.md"] = Text("# Frost dates"),
            [@"C:\garden\attachments\tomato.png"] = PngBytes,
        });
    }

    /// <summary>
    /// Registers the adapter over a file system and builds the service provider. The caller disposes it.
    /// </summary>
    /// <param name="fileSystem">The file system the adapter reads.</param>
    /// <returns>The service provider.</returns>
    public static ServiceProvider CreateProvider(IFileSystem fileSystem)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(fileSystem);
        services.AddMarkdownAdapter();
        return services.BuildServiceProvider();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Encodes a fake file's text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Its UTF-8 bytes.</returns>
    private static byte[] Text(string text)
    {
        return Encoding.UTF8.GetBytes(text);
    }

    #endregion
}
