namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Concurrent;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Remembers the image tokens each document's latest two renders issued, so the reader opens those files and no
/// others (PRD IMG-7). Safe to use from several threads at once.
/// </summary>
/// <remarks>
/// Documents are told apart by location. Documents not yet saved share one entry until tabs give each document an
/// identity of its own.
/// </remarks>
internal sealed class ImageCatalog
{
    #region Private Fields

    /// <summary>
    /// The images of each document's latest two renders, by the document's full path; empty for a document not yet
    /// saved.
    /// </summary>
    private readonly ConcurrentDictionary<string, ImageGenerations> _documents =
        new ConcurrentDictionary<string, ImageGenerations>(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Methods

    /// <summary>
    /// Records a render's images. The document's previous render stays open; the one before it no longer does.
    /// </summary>
    /// <param name="location">The document's location, or <see langword="null"/> for a document not yet saved.</param>
    /// <param name="images">The render's images.</param>
    public void Remember(DocumentLocation? location, ImageResource[] images)
    {
        ArgumentNullException.ThrowIfNull(images);
        CataloguedImage[] current = images
            .Where(static image => image.Token is not null && image.Path is not null)
            .Select(static image => new CataloguedImage { Token = image.Token!.Value, Path = image.Path!.Value })
            .DistinctBy(static image => image.Token)
            .ToArray();
        this._documents.AddOrUpdate(
            KeyOf(location),
            _ => new ImageGenerations { Current = current, Previous = [] },
            (_, generations) => new ImageGenerations { Current = current, Previous = generations.Current });
    }

    /// <summary>
    /// Finds the file a token opens.
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>The file, or <see langword="null"/> when no document's latest two renders issued the token.</returns>
    public FilePath? Find(ImageToken token)
    {
        return this._documents.Values
            .SelectMany(static generations => generations.Current.Concat(generations.Previous))
            .Where(image => image.Token == token)
            .Select(static image => (FilePath?)image.Path)
            .FirstOrDefault();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives a document's key in the catalog.
    /// </summary>
    /// <param name="location">The document's location.</param>
    /// <returns>The full path, or an empty string for a document not yet saved.</returns>
    private static string KeyOf(DocumentLocation? location)
    {
        return location is null ? string.Empty : location.Value.Value;
    }

    #endregion
}
